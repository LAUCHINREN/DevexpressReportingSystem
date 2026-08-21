#!/bin/bash
# DevExpress's report designer uses SkiaSharp for font enumeration, which
# depends on libfontconfig.so.1 — not present on Amazon Linux 2023's minimal
# base image by default. Without this, opening the Designer throws
# System.TypeInitializationException from SkiaSharp.SKFontManager. Runs on
# every deploy so it survives instance replacement.
dnf install -y fontconfig
