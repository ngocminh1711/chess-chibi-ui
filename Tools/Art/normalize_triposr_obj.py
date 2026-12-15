"""Convert a baked TripoSR OBJ from Z-up to a board-sized Unity Y-up OBJ."""

import argparse
from pathlib import Path


def orient(values):
    x, y, z = values
    return (-y, z, -x)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    if args.source.resolve() == args.destination.resolve():
        parser.error("source and destination must differ")

    low = [float("inf")] * 3
    high = [float("-inf")] * 3
    with args.source.open() as source:
        for line in source:
            if line.startswith("v "):
                point = orient(tuple(map(float, line.split()[1:4])))
                low = [min(a, b) for a, b in zip(low, point)]
                high = [max(a, b) for a, b in zip(high, point)]
    size = [b - a for a, b in zip(low, high)]
    if min(size) <= 0:
        parser.error("mesh must have nonzero bounds")
    scale = min(.96 / size[0], 1.25 / size[1], .96 / size[2])
    origin = ((low[0] + high[0]) / 2, low[1], (low[2] + high[2]) / 2)

    with args.source.open() as source, args.destination.open("w") as output:
        for line in source:
            if line.startswith(("v ", "vn ")):
                fields = line.split()
                point = orient(tuple(map(float, fields[1:4])))
                if fields[0] == "v":
                    point = tuple((v - o) * scale for v, o in zip(point, origin))
                output.write(fields[0] + " " + " ".join(f"{v:.8g}" for v in point) + "\n")
            else:
                output.write(line)


if __name__ == "__main__":
    main()
