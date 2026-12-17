// A generic car drawn as flat shapes: the website uses a 3D library for this, the phone works the
// shapes out itself so it needs no extra package. Units and camera are the same as on the website.
const camera = [4.5, 3, 5.5];
const target = [0, 0.8, 0];
const light = normalize([3, 6, 4]);
const focal = 1 / Math.tan((45 * Math.PI) / 360);

const bodyColor = [74, 94, 127];
const glassColor = [159, 198, 224];
const bodySide = 0.9;
const wheelRadius = 0.45;
const wheelOutside = 1.2;
const wheelCenters = [[1.5, 1], [1.5, -1], [-1.5, 1], [-1.5, -1]];
const markerPositions = [
  [1.4, 1.7, 0.9], [1.4, 1.7, -0.9], [-1.4, 1.7, 0.9], [-1.4, 1.7, -0.9],
  [0.4, 1.9, 1.0], [0.4, 1.9, -1.0], [-0.6, 1.9, 1.0], [-0.6, 1.9, -1.0]
];

function subtract(a, b) {
  return [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
}

function dot(a, b) {
  return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
}

function cross(a, b) {
  return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
}

function normalize(a) {
  const length = Math.hypot(...a);
  return a.map((value) => value / length);
}

const forward = normalize(subtract(target, camera));
const right = normalize(cross(forward, [0, 1, 0]));
const up = cross(right, forward);

function turn([x, y, z], angle) {
  return [x * Math.cos(angle) + z * Math.sin(angle), y, z * Math.cos(angle) - x * Math.sin(angle)];
}

// A box whose roof can be shorter and narrower than its floor.
function box(floorY, roofY, [floorX1, floorX2, floorZ], [roofX1, roofX2, roofZ]) {
  const floor = [[floorX1, floorY, -floorZ], [floorX2, floorY, -floorZ], [floorX2, floorY, floorZ], [floorX1, floorY, floorZ]];
  const roof = [[roofX1, roofY, -roofZ], [roofX2, roofY, -roofZ], [roofX2, roofY, roofZ], [roofX1, roofY, roofZ]];
  const sides = floor.map((_, index) => {
    const next = (index + 1) % 4;
    return [floor[index], roof[index], roof[next], floor[next]];
  });
  return [...sides, [...roof].reverse()];
}

const lowerBody = box(0.1, 1, [-2.2, 2.2, bodySide], [-2.2, 2.2, bodySide]);
const cabin = box(1, 1.75, [-1.4, 1, 0.8], [-1, 0.45, 0.68]);

function circle([x, z], radius, side) {
  return Array.from({ length: 20 }, (_, index) => {
    const angle = (index / 20) * Math.PI * 2;
    return [x + Math.cos(angle) * radius, wheelRadius + Math.sin(angle) * radius, Math.sign(z) * side];
  });
}

function outline(points) {
  const sorted = [...points].sort((a, b) => a[0] - b[0] || a[1] - b[1]);
  const half = (list) => {
    const chain = [];
    list.forEach((point) => {
      while (chain.length > 1) {
        const [a, b] = chain.slice(-2);
        if ((b[0] - a[0]) * (point[1] - a[1]) - (b[1] - a[1]) * (point[0] - a[0]) > 0) break;
        chain.pop();
      }
      chain.push(point);
    });
    return chain.slice(0, -1);
  };
  return [...half(sorted), ...half([...sorted].reverse())];
}

function shade(color, brightness) {
  return `rgb(${color.map((value) => Math.round(value * brightness)).join(",")})`;
}

/** Everything to draw, back to front, for a car turned by the given angle. */
function carModelShapes(angle, width, height) {
  const place = (point) => {
    const ray = subtract(turn(point, angle), camera);
    const scale = (focal * height) / 2 / dot(ray, forward);
    return [width / 2 + dot(ray, right) * scale, height / 2 - dot(ray, up) * scale, scale];
  };
  const text = (points) => points.map(([x, y]) => `${x.toFixed(1)},${y.toFixed(1)}`).join(" ");

  const solid = (faces, color, opacity) => faces.flatMap((face) => {
    const points = face.map((point) => turn(point, angle));
    const normal = normalize(cross(subtract(points[1], points[0]), subtract(points[2], points[0])));
    if (dot(normal, subtract(camera, points[0])) <= 0) return [];
    return [{ points: text(face.map(place)), fill: shade(color, 0.55 + 0.45 * Math.max(0, dot(normal, light))), opacity }];
  });

  const cameraSide = turn(camera, -angle)[2];
  const isNear = ([, z]) => cameraSide * Math.sign(z) > bodySide;
  const wheel = (center) => {
    const tyre = outline([...circle(center, wheelRadius, 0.8), ...circle(center, wheelRadius, wheelOutside)].map(place));
    const shapes = [{ points: text(tyre), fill: "#26282c", opacity: 1 }];
    if (cameraSide * Math.sign(center[1]) > wheelOutside) {
      shapes.push({ points: text(circle(center, 0.27, wheelOutside).map(place)), fill: "#8b9097", opacity: 1 });
    }
    return shapes;
  };

  return {
    shapes: [
      ...wheelCenters.filter((center) => !isNear(center)).flatMap(wheel),
      ...solid(lowerBody, bodyColor, 1),
      ...solid(cabin, glassColor, 0.9),
      ...wheelCenters.filter(isNear).flatMap(wheel)
    ],
    markers: markerPositions.map((position) => {
      const [x, y, scale] = place(position);
      return { x, y, radius: scale * 0.14 };
    })
  };
}

module.exports = { carModelShapes, markerCount: markerPositions.length };
