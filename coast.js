// A small pixel landscape, painted at native resolution and scaled by CSS.
const canvas = document.querySelector("canvas"),
  c = canvas.getContext("2d");
let seed, scene, glints, stars;
const random = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
function fill(color, x, y, w = 1, h = 1) {
  c.fillStyle = color;
  c.fillRect(Math.floor(x), Math.floor(y), Math.ceil(w), Math.ceil(h));
}
function ellipse(color, x, y, w, h) {
  for (let i = -h; i <= h; i++) {
    const r = w * Math.sqrt(1 - (i * i) / (h * h));
    fill(color, x - r, y + i, 2 * r + 1);
  }
}
function gradient(y, h, colors) {
  const g = c.createLinearGradient(0, y, 0, y + h);
  colors.forEach((color, i) => g.addColorStop(i / (colors.length - 1), color));
  fill(g, 0, y, canvas.width, h);
}
function pine(x, y, h, color, lit) {
  fill(color, x, y - h, 1, h);
  for (let i = 2; i < h * 0.88; i++) {
    const w = Math.floor(((i % 5) * 0.48 + i * 0.15) * (0.45 + random() * 0.7));
    fill(color, x - w, y - h + i, w * 2 + 1);
    if (lit && random() < 0.55) fill(lit, x - w, y - h + i);
  }
}
function draw() {
  seed = 82;
  glints = [];
  stars = [];
  const H = (canvas.height = Math.max(
    254,
    Math.min(480, Math.round(innerHeight / 2.45)),
  ));
  const W = (canvas.width = Math.max(
    180,
    Math.round((H * innerWidth) / innerHeight),
  ));
  const narrow = innerWidth <= 700;
  const sea = Math.floor(H * (narrow ? 0.735 : 0.695)),
    sun = W * (narrow ? 0.19 : 0.218),
    r = Math.round(Math.min(H * 0.063, W * 0.084));
  gradient(0, sea, [
    "#141635",
    "#2f3270",
    "#5f539b",
    "#ac6fa3",
    "#f38986",
    "#ffca83",
  ]);
  for (let i = 0; i < W * 0.7; i++) {
    const x = random() * W,
      y = random() * sea * 0.69;
    fill("#fff6da" + (random() > 0.6 ? "ad" : "55"), x, y);
    if (i % 17 === 0) {
      fill("#ffeac590", x - 1, y, 3);
      fill("#ffeac590", x, y - 1, 1, 3);
      stars.push([x, y]);
    }
  }
  const sy = sea - r * 0.95;
  const halo = c.createRadialGradient(sun, sy, r, sun, sy, r * 5);
  halo.addColorStop(0, "#ffbe61d9");
  halo.addColorStop(1, "#ff9f5400");
  fill(halo, 0, 0, W, sea);
  ellipse("#fff6bb", sun, sy, r, r);
  for (let i = 0; i < 5; i++)
    fill("#ffbb78", sun - r, sy + r * 0.3 + i * 3, r * 2);
  // Banks of broken, sunlit clouds
  for (const side of [0, 1]) {
    for (let j = 0; j < 24; j++) {
      const v = random(),
        x = W * (side + (side ? -1 : 1) * random() * (0.17 + v * 0.23)),
        y = sea * (0.27 + 0.69 * v);
      const w = (0.024 + random() * 0.09) * W,
        h = H * (0.009 + 0.039 * random()) * (1 - v * 0.7);
      const tone = v < 0.45 ? "#675494" : v < 0.8 ? "#aa6594" : "#f68b85";
      const edge = v < 0.45 ? "#ba719e" : v < 0.8 ? "#ff9591" : "#ffd08e";
      fill(edge, x - w * 1.2, y, w * 2.5);
      for (let k = 0; k < 13; k++) {
        const dx = (random() * 2 - 1) * w,
          dy = Math.round(h * (1 - Math.abs(dx) / w) * random());
        ellipse(edge, x + dx, y - dy + 1, w * 0.32, dy);
        ellipse(tone, x + dx, y - dy, w * 0.34, dy);
      }
      for (let k = 0; k < 5; k++)
        fill(
          edge,
          x + (random() * 3 - 1.5) * w,
          y + random() * 6,
          w * random() * 0.5,
        );
    }
  }
  for (let i = 0; i < 7; i++) {
    let x = W * (0.12 + random() * 0.18),
      y = sea * (0.58 + random() * 0.2);
    fill("#443566", x, y, 2);
    fill("#443566", x + 2, y + 1, 2);
    fill("#443566", x + 4, y - 1, 2);
  }
  gradient(sea, H - sea, [
    "#fa9a89",
    "#b86b94",
    "#614c88",
    "#323571",
    "#161a43",
  ]);
  for (let i = 0; i < W * 5; i++) {
    let y = random() * (H - sea),
      x = random() * W;
    const glow = Math.abs(x - sun) < r * (random() * 1.6 + (y / H) * 2);
    fill(
      glow ? "#ffde8d" : random() > 0.5 ? "#ffd4c338" : "#27195944",
      x,
      sea + y,
      random() * (3 + (24 * y) / H),
    );
    if (glow || i % 6 === 0) glints.push([x, sea + y]);
  }
  // Distant islands, cliffs and the forest
  function ridge(side, span, height, base, color, top, trees) {
    let noise = 0;
    for (let i = 0; i < span; i++) {
      const x = side ? W - i - 1 : i,
        t = i / span;
      noise = noise * 0.93 + (random() - 0.5) * 3;
      const y = Math.floor(
        base -
          (1 - t) *
            (height * (0.85 + Math.sin(i * 0.06) * 0.15) +
              noise +
              4 * Math.sin(i * 0.16)),
      );
      const foot =
        base <= sea || base === H
          ? base
          : base -
            Math.floor(
              (base - sea) * (0.32 + 0.46 * Math.cos(i * 0.05)) * (1 - t),
            );
      fill(color, x, y, 1, Math.max(1, foot - y + 1));
      fill(top, x, y, 1, 1 + random() * 3);
      if (random() < 0.18)
        fill(top, x, y + random() * (base - y), 1, random() * 4);
      if (trees && random() < 0.42)
        pine(x, y + 2, Math.floor((1 - t) * random() * trees + 3), color, top);
    }
  }
  ridge(1, W * 0.55, H * 0.17, sea, "#955788", "#b16a91");
  ridge(0, W * 0.19, H * 0.1, sea + 1, "#ac6388", "#d37388");
  ridge(1, W * 0.37, H * 0.14, sea + 6, "#593e78", "#78477b", 9);
  ridge(0, W * 0.16, H * 0.13, sea + 12, "#513870", "#7f4874", 14);
  ridge(1, W * 0.29, H * 0.19, sea + 22, "#291f50", "#513166", 18);
  const x = Math.floor(W * (narrow ? 0.854 : 0.827)),
    y = sea - Math.floor(H * (narrow ? 0.048 : 0.083));
  // Lighthouse and keeper's cottage
  const dark = "#281d46";
  for (let i = 0; i < 40; i++) {
    const w = 4 + Math.floor(i / 11),
      stripe = i > 11 && i < 21;
    fill(stripe ? "#9f3c57" : "#947491", x - w, y - 40 + i, w * 2);
    fill(stripe ? "#ff7758" : "#ffdda6", x - w, y - 40 + i, w);
    fill(dark, x + w - 2, y - 40 + i, 2);
  }
  for (let i = 0; i < 3; i++) fill(dark, x - 2, y - 34 + i * 12, 2, 4);
  fill(dark, x - 9, y - 42, 18, 3);
  fill(dark, x - 6, y - 52, 12, 10);
  fill("#ffa53c", x - 5, y - 50, 10, 7);
  fill("#fffcbb", x - 3, y - 50, 6, 6);
  for (let i = 0; i < 8; i++) fill(dark, x - 8 + i, y - 51 - i, 16 - 2 * i);
  fill(dark, x, y - 62, 1, 6);
  fill("#ff7953", x, y - 62, 5, 2);
  for (let i = -8; i <= 8; i += 4) fill(dark, x + i, y - 45, 1, 4);
  fill(dark, x - 8, y - 45, 17);
  const light = c.createRadialGradient(x, y - 47, 1, x, y - 47, 22);
  light.addColorStop(0, "#fff6ac");
  light.addColorStop(0.24, "#ffb2437f");
  light.addColorStop(1, "#f7904200");
  fill(light, x - 22, y - 69, 44, 44);
  fill("#634065", x + 6, y - 10, 19, 11);
  for (let i = 0; i < 7; i++) fill(dark, x + 4 + i, y - 10 - i, 24 - i * 2);
  for (let i = 0; i < 3; i++) fill("#ffb654", x + 9 + i * 5, y - 7, 2, 4);
  for (let i = 0; i < sea - y + 25; i++) {
    const edge =
      x - 9 - Math.round(i * 0.43 + Math.sin(i * 0.25) * 3 + random() * 3);
    fill("#201c45", edge, y + i, W - edge);
    fill("#523466", edge, y + i, random() * 4);
    for (let j = 0; j < 4; j++)
      fill("#322657", edge + random() * 23, y + i, random() * 3, 2);
  }
  for (let i = 0; i < W * 0.11; i++)
    pine(
      W - i,
      y + 9,
      Math.round(6 + random() * (W * 0.11 - i) * 0.6),
      dark,
      "#523466",
    );
  for (const side of [0, 1]) {
    ridge(
      side,
      W * (side ? 0.32 : 0.37),
      H * 0.32,
      H,
      "#171838",
      "#302451",
      H * 0.14,
    );
    ridge(
      side,
      W * (side ? 0.25 : 0.27),
      H * 0.26,
      H,
      "#0e1029",
      "#201946",
      H * 0.24,
    );
  }
  scene = c.getImageData(0, 0, W, H);
}
draw();
addEventListener("resize", draw);
if (!matchMedia("(prefers-reduced-motion: reduce)").matches)
  setInterval(() => {
    if (document.hidden) return;
    c.putImageData(scene, 0, 0);
    const t = Date.now() / 850;
    stars.forEach(([x, y], i) => {
      if (Math.cos(t + i) > 0.45) fill("#fffadf", x, y);
    });
    glints.forEach(([x, y], i) => {
      if (
        Math.sin(t * 2 + i) > 0.75 &&
        scene.data[4 * (Math.floor(y) * canvas.width + Math.floor(x))] > 75
      )
        fill("#fff1c566", x, y, 2);
    });
  }, 180);
