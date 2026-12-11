// Stage 3 (pixel.js half): cleanup, idle hair/breath rig, previews. Run: node stage3.js
const fs = require("fs"), path = require("path");
const P = require("./core/pixel.js");
const W3 = path.join(__dirname, "_work3"), MAP = path.join(W3, "mapped"), FIN = path.join(W3, "final"), PRE = path.join(__dirname, "previews");
fs.mkdirSync(FIN, { recursive: true }); fs.mkdirSync(PRE, { recursive: true });
const metrics = JSON.parse(fs.readFileSync(path.join(W3, "metrics.json")));
const COUNTS = { idle: 7, walk: 6, run: 6, fire: 6, jump: 6, crouch: 4, hit: 5, grenade: 7, pose: 2, knife: 3, aimup: 4, aimdiag: 4, aimfwd: 4 };
const BG = [92, 104, 120];
const frames = {}, flash = {}, edge = {};

// ---- 1. cleanup with pixel.js (stray pixels, silhouette bumps), report edge defects before/after
for (const [k, n] of Object.entries(COUNTS)) {
  frames[k] = []; edge[k] = { before: 0, after: 0 };
  for (let i = 0; i < n; i++) {
    let b = P.load(path.join(MAP, `${k}_${i}.png`));
    const e0 = P.edgeCheck(b); edge[k].before += e0.nubs.length + e0.strips.length + e0.holes.length;
    b = P.cleanup(b, { tol: 40 });
    b = P.smoothEdge(b, { fill: true });
    const e1 = P.edgeCheck(b); edge[k].after += e1.nubs.length + e1.strips.length + e1.holes.length;
    frames[k].push(b);
    P.save(b, path.join(FIN, `${k}_${i}.png`));
    const f = path.join(MAP, `flash_${k}_${i}.png`);
    if (fs.existsSync(f)) (flash[k] = flash[k] || {})[i] = P.load(f);
  }
}
// ---- 2. idle built from ONE key frame: breathing (chest rise) + hair sway, via P.Rig on small regions only
const KEY = frames.idle[6];
const rig = new P.Rig(KEY)
  .bone("body", null, 78, 118, 78, 150, 0)
  .bone("torso", "body", 78, 104, 80, 70, 1)
  .bone("head", "torso", 78, 63, 76, 38, 2)
  .bone("hair", "head", 68, 43, 60, 60, 3);
rig.bind({
  joint: 2,
  paint: {
    torso: [[40, 62], [125, 62], [125, 116], [84, 116], [84, 104], [40, 104]],
    head: [[50, 28], [96, 28], [96, 63], [50, 63]],
    hair: [[52, 41], [68, 41], [68, 64], [52, 64]],
  },
});
const N = 8, idleProc = [];
const breath = [0, 0, -0.6, -1, -1, -0.6, 0, 0];
for (let t = 0; t < N; t++) {
  const ph = t / N, b = breath[t];
  const sway = 0.22 * Math.sin(2 * Math.PI * (ph - 0.25)) + 0.05 * Math.sin(4 * Math.PI * ph);
  const out = new P.Buf(160, 180);
  rig.draw(out, 0, 0, {
    torso: { a: 0.012 * Math.sin(2 * Math.PI * ph), dy: Math.round(b) },
    head: { a: 0.015 * Math.sin(2 * Math.PI * (ph - 0.1)) },
    hair: { a: sway },
  });
  idleProc.push(P.smoothEdge(P.cleanup(out, { tol: 40 }), { fill: true }));
}
// ---- 3. run with gun PROTOTYPE: reference run legs/hips + walk2 upper body (gun held) rotated to the run's lean
const walk2 = frames.walk[2];
const protoSrc = new P.Buf(160, 180);
for (let y = 0; y < 112; y++) for (let x = 0; x < 160; x++) protoSrc.px[y * 160 + x] = walk2.px[y * 160 + x];
const upperRig = new P.Rig(protoSrc).bone("upper", null, 78, 110, 80, 60, 0).bind({ joint: 0 });
function protoFrame(runIdx, lean, dx, dy) {
  const run = frames.run[runIdx], out = new P.Buf(160, 180);
  for (let y = 110; y < 180; y++) for (let x = 0; x < 160; x++) if (y >= 126 || x < 95) out.px[y * 160 + x] = run.px[y * 160 + x];
  upperRig.draw(out, 0, 0, { upper: { a: lean, dx, dy } });
  return P.smoothEdge(P.cleanup(out, { tol: 40 }), { fill: true });
}
const proto = [protoFrame(0, 0.20, 2, 3), protoFrame(2, 0.20, 3, 0), protoFrame(4, 0.20, 2, 3)];

// ---- helpers for previews
function onBg(b, crop, extra) {
  crop = crop || [30, 28, 110, 148];
  const c = P.crop(b, crop[0], crop[1], crop[2], crop[3]), bg = P.col(BG);
  const o = new P.Buf(c.w, c.h);
  for (let i = 0; i < c.px.length; i++) o.px[i] = c.px[i] >>> 24 ? c.px[i] : bg;
  if (extra) { const e = P.crop(extra, crop[0], crop[1], crop[2], crop[3]); for (let i = 0; i < e.px.length; i++) if (e.px[i] >>> 24) o.px[i] = e.px[i]; }
  return o;
}
const wide = [10, 28, 140, 148];
const gif = (name, list, delay, crop, fl) => fs.writeFileSync(path.join(PRE, name), P.gif(list.map((b, i) => onBg(b, crop, fl && fl[i])), { delay, scale: 3 }));
gif("stage3_idle.gif", idleProc, 140);
gif("stage3_idle_reference.gif", frames.idle, 150);
gif("stage3_walk.gif", frames.walk, 100);
gif("stage3_run.gif", frames.run, 85, wide);
gif("stage3_fire.gif", frames.fire, 80, [20, 28, 140, 148], flash.fire);
gif("stage3_run_gun_prototype.gif", proto.concat([proto[1]]), 120, wide);
// ---- sheets
const items = [];
for (const [k, n] of Object.entries(COUNTS)) for (let i = 0; i < n; i++) items.push({ buf: onBg(frames[k][i], [20, 28, 120, 148], flash[k] && flash[k][i]), label: `${k}${i}` });
P.save(P.sheet(items, { cols: 10, scale: 1, gap: 4, labelScale: 1 }), path.join(PRE, "stage3_frames_all.png"));
const pairs = [["idle", 0], ["idle", 3], ["walk", 4], ["run", 3], ["fire", 2], ["crouch", 2]], pit = [];
for (const [k, i] of pairs) {
  pit.push({ buf: onBg(P.load(path.join(MAP, `raw_${k}_${i}.png`)), [20, 28, 120, 148]), label: `RAW ${k}${i}` });
  pit.push({ buf: onBg(frames[k][i], [20, 28, 120, 148]), label: `NEW ${k}${i}` });
}
P.save(P.sheet(pit, { cols: 6, scale: 2, gap: 4, labelScale: 1 }), path.join(PRE, "stage3_before_after.png"));
P.save(P.sheet(idleProc.map((b, i) => ({ buf: onBg(b, [30, 28, 100, 148]), label: `idle_proc${i}` })), { cols: 8, scale: 2, gap: 4, labelScale: 1 }), path.join(PRE, "_idleproc.png"));
P.save(P.sheet(proto.map((b, i) => ({ buf: onBg(b, wide), label: `PROTOTYPE run-gun ${i}` })), { cols: 3, scale: 3, gap: 4, labelScale: 1 }), path.join(PRE, "_proto.png"));
P.save(P.sheet([{ buf: P.crop(rig.ownerMap(), 40, 28, 90, 100), label: "idle hair/breath rig owners", scale: 5 }, { buf: rig.legend(2), scale: 1 }], { gap: 8, labelScale: 1 }), path.join(PRE, "stage3_idle_rig.png"));
// ---- colors sheet
const pal = metrics.palette, rowH = 12;
const cs = new P.Buf(900, 40 + pal.length * rowH + 190); cs.clear([22, 22, 26]);
P.text(cs, 6, 4, `MASTER PALETTE ${metrics.palette_colors} COLORS, ONE RAMP PER MATERIAL`, [235, 235, 235], 1);
pal.forEach(([name, ramp], j) => { P.text(cs, 6, 20 + j * rowH, name.replace(/[^A-Za-z0-9 :.-]/g, ""), [200, 200, 200], 1); ramp.forEach((c, i) => cs.rect(110 + i * 22, 18 + j * rowH, 110 + i * 22 + 20, 18 + j * rowH + 9, c)); });
let y = 30 + pal.length * rowH;
P.text(cs, 6, y, "MAX PER-MATERIAL MEAN-COLOR DRIFT (RGB DISTANCE) VS KEY FRAME", [235, 235, 235], 1); y += 12;
for (const k of ["idle", "walk", "run", "fire", "aimfwd", "crouch", "grenade"]) {
  const d = metrics.drift[k], mb = Math.max(...d.before), ma = Math.max(...d.after);
  P.text(cs, 6, y, `${k}: BEFORE ${mb.toFixed(1)}  AFTER ${ma.toFixed(1)}`, [180, 220, 255], 1); y += 10;
}
P.text(cs, 6, y + 4, "IDLE PER FRAME  BEFORE: " + metrics.drift.idle.before.join(" "), [255, 200, 160], 1);
P.text(cs, 6, y + 14, "IDLE PER FRAME  AFTER:  " + metrics.drift.idle.after.join(" "), [160, 255, 180], 1);
P.save(P.crop(cs, 0, 0, 900, y + 26), path.join(PRE, "stage3_colors.png"));
const used = new Set(); for (const k in frames) for (const b of frames[k]) for (const c of b.px) if (c >>> 24) used.add(c);
console.log("distinct colors in all final frames:", used.size);
console.log("edge defects (nubs+strips+holes) before/after cleanup:", JSON.stringify(edge));
let hairDiff = 0; { // pixels that differ between consecutive idle_proc frames inside the hair region
  for (let t = 0; t < N; t++) { const a = idleProc[t], b = idleProc[(t + 1) % N]; for (let y = 41; y < 64; y++) for (let x = 50; x < 70; x++) if (a.px[y * 160 + x] !== b.px[y * 160 + x]) hairDiff++; }
  console.log("hair-region changed pixels per frame step:", (hairDiff / N).toFixed(1));
}
console.log("idle proc frames:", idleProc.length, "proto:", proto.length);
