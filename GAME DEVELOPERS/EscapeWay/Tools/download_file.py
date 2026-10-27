#!/usr/bin/env python3
"""Download official tool archives with resumable, verified HTTP ranges."""
import concurrent.futures
import os
from pathlib import Path
import sys
import time
import urllib.request


def download(url, destination, workers=6):
    target = Path(destination)
    target.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(urllib.request.Request(url, method="HEAD"), timeout=40) as response:
        size = int(response.headers["Content-Length"])
    if target.exists() and target.stat().st_size == size:
        print("Already downloaded", target.name, flush=True)
        return target
    chunk = (size + workers - 1) // workers

    def part(index):
        begin, end = index * chunk, min(size, (index + 1) * chunk) - 1
        output = Path(str(target) + ".part" + str(index))
        for attempt in range(5):
            have = output.stat().st_size if output.exists() else 0
            if have == end - begin + 1:
                return output
            try:
                req = urllib.request.Request(url, headers={"Range": f"bytes={begin + have}-{end}"})
                with urllib.request.urlopen(req, timeout=90) as response:
                    if response.status != 206:
                        raise RuntimeError("Server did not honor byte range")
                    with output.open("ab") as stream:
                        while block := response.read(1024 * 512):
                            stream.write(block)
                if output.stat().st_size != end - begin + 1:
                    raise RuntimeError("Incomplete HTTP range")
                print(target.name, "part", index + 1, "complete", flush=True)
                return output
            except Exception as exc:
                print(target.name, "retry", index, attempt, str(exc), flush=True)
                time.sleep(min(2 ** attempt, 15))
        raise RuntimeError("Download failed: " + str(output))

    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as pool:
        parts = list(pool.map(part, range(workers)))
    with target.open("wb") as stream:
        for p in parts:
            with p.open("rb") as source:
                while block := source.read(1024 * 1024):
                    stream.write(block)
            p.unlink()
    assert target.stat().st_size == size
    print("Downloaded", target.name, size, flush=True)
    return target


if __name__ == "__main__":
    download(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 6)
