#!/usr/bin/env python3
"""Deprecated legacy firmware metadata validator.

This command intentionally does not validate firmware integrity, Samsung Knox
state, bootloader state, SELinux state, TIMA/RKP state, carrier configuration,
or CTIA OTA compliance. A JSON manifest is self-declared input and cannot prove
those properties. Use a separately authorized, read-only measurement process
and an independently sourced, authenticated reference before making such claims.

Exit code 2 means the requested verification was not performed.
"""
from __future__ import annotations

import argparse
import sys


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description=(
            "Deprecated: metadata-only firmware claims cannot establish device "
            "integrity or CTIA compliance."
        )
    )
    parser.add_argument(
        "manifest",
        nargs="?",
        help="Legacy manifest path (accepted for compatibility; never read).",
    )
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)

    print("STATUS: NOT_VERIFIED")
    print(
        "This legacy metadata-only validator is disabled. Self-declared manifest "
        "fields cannot establish firmware authenticity, device state, hardware "
        "attestation, Samsung Knox status, or CTIA certification."
    )
    if args.manifest:
        print("A manifest path was supplied, but the file was not read or modified.")
    print("No device, USB, network, firmware-flashing, or privileged operation was performed.")
    print(
        "Use an authorized read-only measurement workflow and independently "
        "authenticated reference data before assessing integrity."
    )
    return 2


if __name__ == "__main__":
    sys.exit(main())
