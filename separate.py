"""Local CPU source separation."""

import argparse

import hashlib
import json
import os
import sys
from datetime import datetime
from pathlib import Path


def save_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def separate(source, output, threads):
    import numpy as np
    import soundfile as sf
    import torch
    from demucs.apply import apply_model
    from demucs.pretrained import get_model
    from torchaudio.functional import resample

    torch.set_num_threads(threads)
    # Demucs' official checkpoint stores model classes as well as tensors.
    os.environ["TORCH_FORCE_NO_WEIGHTS_ONLY_LOAD"] = "1"
    model = get_model("htdemucs").cpu().eval()
    audio, sample_rate = sf.read(str(source), dtype="float32", always_2d=True)
    if audio.shape[1] == 1:
        audio = np.repeat(audio, 2, axis=1)
    if audio.shape[1] != 2 or not np.isfinite(audio).all():
        raise ValueError("Expected finite mono or stereo audio")
    wav = torch.from_numpy(audio.T.copy())
    if sample_rate != model.samplerate:
        wav = resample(wav, sample_rate, model.samplerate)
    reference = wav.mean(0)
    mean, std = reference.mean(), reference.std()
    if std.item() < 1e-8:
        raise ValueError("Input is silent")
    with torch.inference_mode():
        stems = apply_model(
            model, ((wav - mean) / std)[None], device="cpu", shifts=0,
            split=True, overlap=0.25, segment=2, num_workers=0, progress=True,
        )[0] * std + mean
    stems = stems.cpu().numpy()
    if not np.isfinite(stems).all() or stems.shape[-1] != wav.shape[-1]:
        raise RuntimeError("Invalid separator output")
    for name, samples in zip(model.sources, stems):
        sf.write(str(output / f"{name}.wav"), samples.T, model.samplerate, subtype="FLOAT")
    mixture = wav.numpy()
    error = float(np.sqrt(np.mean((stems.sum(axis=0) - mixture) ** 2)))
    manifest = {
        "source": source.name, "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "model": "htdemucs", "device": "cpu", "threads": threads, "segment_seconds": 2,
        "sample_rate": model.samplerate, "frames": int(wav.shape[-1]),
        "sources": list(model.sources), "remix_rms_error": error,
        "mixture_rms": float(np.sqrt(np.mean(mixture ** 2))),
        "authorization_status": "PENDING", "usage": "LOCAL_LEARNING_ONLY",
        "quality": "AI separation; leakage and artifacts require listening review",
    }
    save_json(output / "separation.json", manifest)
    return manifest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["separate"])
    parser.add_argument("source", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--threads", type=int, default=2, choices=range(1, 5))
    args = parser.parse_args()
    source = args.source.resolve(strict=True)
    if source.suffix.lower() not in {".wav", ".mp3", ".flac", ".ogg", ".aif", ".aiff"}:
        parser.error("Choose an audio file")
    root = Path(sys.executable).parent
    os.environ["TORCH_HOME"] = str(root / "models")
    os.environ["NUMBA_CACHE_DIR"] = str(root / "numba-cache")
    os.environ["OMP_NUM_THREADS"] = str(args.threads)
    os.environ["OPENBLAS_NUM_THREADS"] = str(args.threads)
    os.environ["MKL_NUM_THREADS"] = str(args.threads)
    destination = args.output.resolve() / f"{source.stem}_{args.action}_{datetime.now():%Y%m%d_%H%M%S_%f}"
    destination.mkdir(parents=True, exist_ok=False)
    result = separate(source, destination, args.threads)
    print(json.dumps({"output": str(destination), **result}, ensure_ascii=True))


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, RuntimeError, ImportError) as error:
        print(f"Processing failed: {error}", file=sys.stderr)
        raise SystemExit(1)
