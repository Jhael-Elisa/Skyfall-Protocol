#!/usr/bin/env python3
# -*- coding: utf-8 -*-
replacements = {
    "\u00c3\u00a1": "\u00e1",
    "\u00c3\u00a9": "\u00e9",
    "\u00c3\u00ad": "\u00ed",
    "\u00c3\u00b3": "\u00f3",
    "\u00c3\u00ba": "\u00fa",
    "\u00c3\u00b1": "\u00f1",
    "\u00c3\u201c": "\u00d3",
    "\u00c3\u2018": "\u00d1",
    "\u00c3\u0153": "\u00dc",
    "\u00c3\u00bc": "\u00fc",
    "\u00c3\u2021": "\u00c7",
    "\u00c3\u00a7": "\u00e7",
    "\u00c3\u20ac": "\u00c0",
    "\u00c3\u00a2": "\u00e2",
    "\u00c3\u00aa": "\u00ea",
    "\u00c3\u00b4": "\u00f4",
    "\u00c3\u00bb": "\u00fb",
    "\u00c3\u00a4": "\u00e4",
    "\u00c3\u00ab": "\u00eb",
    "\u00c3\u00af": "\u00ef",
    "\u00c3\u00b6": "\u00f6",
    "\u00c3\u00bf": "\u00ff",
    "\u00c3\u00a6": "\u00e6",
    "\u00c3\u00b8": "\u00f8",
    "\u00c3\u00a0": "\u00e0",
    "\u00c3\u00a8": "\u00e8",
    "\u00c3\u00ac": "\u00ec",
    "\u00c3\u00b2": "\u00f2",
    "\u00c3\u00b9": "\u00f9",
    "\u00c3\u0083": "\u00c3",
    "\u00c3\u0083\u00c2\u00a1": "\u00e1",
    "\u00c3\u0083\u00c2\u00a9": "\u00e9",
    "\u00c3\u0083\u00c2\u00ad": "\u00ed",
    "\u00c3\u0083\u00c2\u00b3": "\u00f3",
    "\u00c3\u0083\u00c2\u00ba": "\u00fa",
    "\u00c3\u0083\u00c2\u00b1": "\u00f1",
    "\u00c3\u0083\u00e2\u201c": "\u00d3",
    "\u00c3\u0083\u00c2\u2018": "\u00d1",
    "\u00c3\u0083\u00c2\u0153": "\u00dc",
    "\u00c3\u0083\u00c2\u00bc": "\u00fc",
}

import os
root = r"C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts"
fixed = 0
for dirpath, dirnames, filenames in os.walk(root):
    for fname in filenames:
        if fname.endswith(".cs"):
            fpath = os.path.join(dirpath, fname)
            with open(fpath, 'r', encoding='utf-8') as f:
                content = f.read()
            original = content
            for k, v in replacements.items():
                content = content.replace(k, v)
            if content != original:
                with open(fpath, 'w', encoding='utf-8') as f:
                    f.write(content)
                fixed += 1
                print(f"Fixed: {fpath}")
print(f"Total files fixed: {fixed}")
