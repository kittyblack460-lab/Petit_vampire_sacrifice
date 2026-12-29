#!/usr/bin/env python3
"""File d'attente du Mac mini : 2 constructions au plus en meme temps, tous essais confondus. Usage : fx_file.py COMMANDE [ARGS...]"""
import fcntl, os, subprocess, sys, time
while True:
    for i in range(2):
        f = open(f'/tmp/crimson_mini_place_{i}', 'w')
        try:
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            f.close(); continue
        sys.exit(subprocess.call(sys.argv[1:]))
    time.sleep(2)
