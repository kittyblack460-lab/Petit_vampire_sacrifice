// 4-frame walk cycle generator for extracted landing characters.

export function generateWalkFrames(baseRgba, bw, bh, cfg) {
  const padX = 4, padTop = 4, padBot = 2;
  const fw = bw + padX * 2;
  const fh = bh + padTop + padBot;
  const splitY = Math.round(bh * cfg.splitRatio);
  const legMidX = Math.round(bw * (cfg.hasCape ? 0.68 : 0.50));
  const capeSplitX = cfg.hasCape ? Math.round(bw * cfg.capeSplitRatio) : -1;
  const collarY = Math.round(bh * 0.42);

  function makeFrame(opts) {
    const out = new Uint8Array(fw * fh * 4);
    const put = (dx, dy, r, g, b, a) => {
      if (a === 0 || dx < 0 || dy < 0 || dx >= fw || dy >= fh) return;
      const di = (dy * fw + dx) * 4;
      out[di] = r; out[di + 1] = g; out[di + 2] = b; out[di + 3] = a;
    };

    for (let y = splitY - 2; y < bh; y++) {
      for (let x = 0; x < bw; x++) {
        const si = (y * bw + x) * 4;
        if (baseRgba[si + 3] === 0) continue;
        if (cfg.hasCape && x < capeSplitX && y >= collarY) continue;
        let dx = padX + x, dy = padTop + y;
        if (y >= splitY) {
          const isFront = x >= legMidX;
          const tLeg = (y - splitY) / Math.max(1, bh - 1 - splitY);
          const shiftX = isFront ? opts.frontLegDx : opts.backLegDx;
          const shiftY = isFront ? opts.frontLegDy : opts.backLegDy;
          dx += Math.round(shiftX * (0.45 + 0.55 * tLeg));
          dy += (tLeg > 0.45) ? shiftY : 0;
        } else {
          dy += opts.bodyDy;
        }
        put(dx, dy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
      }
    }

    if (cfg.hasCape) {
      for (let y = collarY; y < bh; y++) {
        for (let x = 0; x < capeSplitX + 2; x++) {
          const si = (y * bw + x) * 4;
          if (baseRgba[si + 3] === 0) continue;
          const tCape = (y - collarY) / Math.max(1, bh - 1 - collarY);
          const billowDx = Math.round(opts.capeDx * tCape);
          const billowDy = opts.bodyDy + ((tCape > 0.65 && x < capeSplitX * 0.65) ? opts.capeLiftDy : 0);
          put(padX + x + billowDx, padTop + y + billowDy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
        }
      }
    }

    for (let y = 0; y < splitY; y++) {
      for (let x = 0; x < bw; x++) {
        if (cfg.hasCape && x < capeSplitX && y >= collarY) continue;
        const si = (y * bw + x) * 4;
        if (baseRgba[si + 3] === 0) continue;
        put(padX + x, padTop + y + opts.bodyDy, baseRgba[si], baseRgba[si + 1], baseRgba[si + 2], 255);
      }
    }

    // Complete girl_7's left-clipped silhouette cleanly within existing 4px left padding
    // (hidden behind the left stone border at t=0, natural rounded back while walking)
    if (cfg.id === 'girl_7') {
      for (let y = 2; y < bh - 2; y++) {
        const dy = padTop + y + (y < splitY ? opts.bodyDy : 0);
        if (dy < 0 || dy >= fh) continue;
        const srcIdx = (dy * fw + padX) * 4;
        if (out[srcIdx + 3] === 0) continue;
        const r = out[srcIdx], g = out[srcIdx + 1], b = out[srcIdx + 2];
        // Rounded taper: narrower at top of crown/hair & bottom skirt hem, fuller at head/cloak
        const isTopCorner = y < 8;
        const isNeck = y >= 36 && y <= 46;
        const isHem = y > bh - 10;
        const ext = isTopCorner ? 1 : (isNeck ? 2 : (isHem ? 2 : 3));
        for (let k = 1; k <= ext; k++) {
          const isOutline = (k === ext);
          const sr = isOutline ? 16 : Math.max(0, Math.round(r * (1 - 0.14 * k)));
          const sg = isOutline ? 12 : Math.max(0, Math.round(g * (1 - 0.14 * k)));
          const sb = isOutline ? 24 : Math.max(0, Math.round(b * (1 - 0.12 * k)));
          put(padX - k, dy, sr, sg, sb, 255);
        }
      }
    }

    if (opts.bodyDy < 0) {
      const seamY = padTop + splitY + opts.bodyDy;
      for (let y = seamY; y <= padTop + splitY + 1; y++) {
        if (y < 1 || y >= fh - 1) continue;
        for (let x = 1; x < fw - 1; x++) {
          const i = (y * fw + x) * 4;
          if (out[i + 3] !== 0) continue;
          const up = ((y - 1) * fw + x) * 4;
          const dn = ((y + 1) * fw + x) * 4;
          const dn2 = (y + 2 < fh) ? ((y + 2) * fw + x) * 4 : dn;
          if (out[up + 3] === 255 && (out[dn + 3] === 255 || out[dn2 + 3] === 255)) {
            out[i] = out[up]; out[i + 1] = out[up + 1]; out[i + 2] = out[up + 2]; out[i + 3] = 255;
          }
        }
      }
    }

    for (let y = padTop + splitY; y < fh - 2; y++) {
      for (let x = 2; x < fw - 2; x++) {
        const i = (y * fw + x) * 4;
        if (out[i + 3] !== 0) continue;
        const lf = (y * fw + (x - 1)) * 4;
        const rt = (y * fw + (x + 1)) * 4;
        if (out[lf + 3] === 255 && out[rt + 3] === 255) {
          out[i] = out[lf]; out[i + 1] = out[lf + 1]; out[i + 2] = out[lf + 2]; out[i + 3] = 255;
        }
      }
    }
    return out;
  }

  const f0 = new Uint8Array(fw * fh * 4);
  for (let y = 0; y < bh; y++) {
    for (let x = 0; x < bw; x++) {
      const si = (y * bw + x) * 4;
      if (baseRgba[si + 3] === 0) continue;
      const di = ((padTop + y) * fw + (padX + x)) * 4;
      f0[di] = baseRgba[si]; f0[di + 1] = baseRgba[si + 1]; f0[di + 2] = baseRgba[si + 2]; f0[di + 3] = 255;
    }
  }
  const f1 = makeFrame({ bodyDy: -2, frontLegDx: 3, frontLegDy: -2, backLegDx: -2, backLegDy: 0, capeDx: -2, capeLiftDy: -1 });
  const f2 = makeFrame({ bodyDy: 1,  frontLegDx: -1, frontLegDy: 0, backLegDx: 1,  backLegDy: 0, capeDx: -1, capeLiftDy: 0 });
  const f3 = makeFrame({ bodyDy: -2, frontLegDx: -2, frontLegDy: 0, backLegDx: 3,  backLegDy: -2, capeDx: -3, capeLiftDy: -2 });
  return { w: fw, h: fh, padX, padTop, list: [f0, f1, f2, f3] };
}
