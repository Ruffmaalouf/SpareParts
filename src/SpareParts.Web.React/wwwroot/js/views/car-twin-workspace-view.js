import { h, useCallback, useEffect, useMemo, useRef, useState } from "../core/react-runtime.js";
import { asRows, dateTime, money } from "../core/formatters.js";
import { PageHeader, StatusLine } from "../components/shared.js";
import { read } from "../admin/resource-utils.js";

let threeModulePromise = null;
let gltfLoaderPromise = null;
function loadThree() {
  if (!threeModulePromise) {
    threeModulePromise = import("../vendor/three.module.min.js")
      .catch(() => import("https://unpkg.com/three@0.160.0/build/three.module.js"));
  }
  return threeModulePromise;
}

function loadGltfLoader() {
  if (!gltfLoaderPromise) {
    gltfLoaderPromise = import("../vendor/GLTFLoader.js");
  }
  return gltfLoaderPromise;
}

const selectedCarStorageKey = "spareparts.car-twin.selected-car-id";
const eventTypes = ["Inspection", "MileageUpdate", "ConditionChange", "LocationMove", "Note"];
const eventTypeLabels = {
  Inspection: "Inspection",
  MileageUpdate: "Mileage update",
  ConditionChange: "Condition change",
  LocationMove: "Location move",
  Note: "Note"
};
const timelineDotByEventType = {
  Purchased: "info",
  Received: "info",
  PartListed: "muted",
  PartSold: "success",
  WholesaleSale: "success",
  Inspection: "warning",
  MileageUpdate: "muted",
  ConditionChange: "warning",
  LocationMove: "muted",
  Note: "muted"
};

function carTitle(car) {
  const title = read(car, "car") || `Used car #${read(car, "id")}`;
  const year = read(car, "modelYear");
  return year ? `${title} / ${year}` : title;
}

function DetailTile({ label, value }) {
  return h("div", { className: "passport-admin-detail" },
    h("span", null, label),
    h("strong", null, value || "Not recorded")
  );
}

function TimelineView({ events }) {
  if (!events.length) return h("p", { className: "empty-state" }, "No timeline events recorded yet.");
  return h("div", { className: "timeline" },
    events.map((event, index) => {
      const dotTone = timelineDotByEventType[read(event, "eventType")] || "muted";
      return h("div", { className: "timeline-item", key: `${read(event, "eventType")}-${index}` },
        h("div", { className: "timeline-node" },
          h("span", { className: `timeline-dot timeline-dot-${dotTone}` }),
          index < events.length - 1 && h("span", { className: "timeline-line" })
        ),
        h("div", { className: "timeline-content" },
          h("div", { className: "timeline-time" }, dateTime(read(event, "occurredAt"))),
          h("div", { className: "timeline-action" },
            read(event, "title"),
            read(event, "isManual") ? h("span", { className: "badge badge-neutral" }, " manual") : null
          ),
          read(event, "description") && h("div", { className: "timeline-detail" }, read(event, "description")),
          read(event, "amountBase") !== "" && h("div", { className: "timeline-detail" }, money(read(event, "amountBase")))
        )
      );
    })
  );
}

const pixelsPerSpinFrame = 18;

function imageSrc(image) {
  const data = read(image, "imageData");
  if (!data) return "";
  return `data:${read(image, "mimeType") || "image/jpeg"};base64,${data}`;
}

function SpinViewer({ images }) {
  const [frame, setFrame] = useState(0);
  const dragRef = useRef(null);

  useEffect(() => { setFrame(0); }, [images]);

  const stopDrag = useCallback(() => {
    dragRef.current = null;
    window.removeEventListener("mousemove", handleMoveRef.current);
    window.removeEventListener("mouseup", stopDragRef.current);
  }, []);
  const stopDragRef = useRef(stopDrag);
  stopDragRef.current = stopDrag;

  const handleMove = useCallback((event) => {
    if (!dragRef.current || images.length < 2) return;
    const deltaX = event.clientX - dragRef.current.startX;
    const frameDelta = Math.trunc(deltaX / pixelsPerSpinFrame);
    const next = ((dragRef.current.startFrame + frameDelta) % images.length + images.length) % images.length;
    setFrame(next);
  }, [images.length]);
  const handleMoveRef = useRef(handleMove);
  handleMoveRef.current = handleMove;

  const startDrag = useCallback((event) => {
    if (images.length < 2) return;
    dragRef.current = { startX: event.clientX, startFrame: frame };
    window.addEventListener("mousemove", handleMoveRef.current);
    window.addEventListener("mouseup", stopDragRef.current);
  }, [frame, images.length]);

  useEffect(() => () => {
    window.removeEventListener("mousemove", handleMoveRef.current);
    window.removeEventListener("mouseup", stopDragRef.current);
  }, []);

  if (images.length === 0) {
    return h("p", { className: "empty-state" }, "Upload photos for this vehicle to build a 360 degree walk-around.");
  }

  return h("div", { className: "spin-viewer" },
    h("img", {
      className: "spin-viewer-image",
      src: imageSrc(images[frame]),
      draggable: false,
      onMouseDown: startDrag,
      alt: "Vehicle walk-around"
    }),
    h("div", { className: "spin-viewer-bar" },
      h("span", null, images.length > 1 ? "Drag to rotate" : "Add more photos for a smoother spin"),
      h("b", null, `${frame + 1} / ${images.length}`)
    )
  );
}

const twinColors = {
  Available: 0x52b76a,
  Reserved: 0x4e9dcc,
  Harvested: 0xd59b38,
  Sold: 0xd66a45,
  Damaged: 0xb73d48,
  Unmapped: 0x6b7280
};

function twinStatus(part) {
  const explicit = String(read(part, "twinStatus") || "");
  const condition = String(read(part, "condition") || "").toLowerCase();
  if (condition.includes("damage") || condition.includes("non-reusable")) return "Damaged";
  return twinColors[explicit] ? explicit : (read(part, "isSold") ? "Sold" : "Harvested");
}

function buildCarGroup(THREE, parts) {
  const group = new THREE.Group();
  const selectable = [];
  const byZone = new Map();
  parts.forEach((part) => {
    const zone = read(part, "twinZone") || "other";
    if (!byZone.has(zone)) byZone.set(zone, part);
  });

  const shell = new THREE.MeshStandardMaterial({ color: 0xd7d9da, metalness: 0.68, roughness: 0.25, transparent: true, opacity: 0.5, side: THREE.DoubleSide });
  const dark = new THREE.MeshStandardMaterial({ color: 0x17191c, metalness: 0.35, roughness: 0.72 });
  const glass = new THREE.MeshStandardMaterial({ color: 0x70899b, roughness: 0.12, transparent: true, opacity: 0.35, side: THREE.DoubleSide });

  const add = (geometry, material, position, rotation = null, parent = group) => {
    const mesh = new THREE.Mesh(geometry, material);
    mesh.position.set(...position);
    if (rotation) mesh.rotation.set(...rotation);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    parent.add(mesh);
    return mesh;
  };

  const addScaled = (geometry, material, position, scale, rotation = null) => {
    const mesh = add(geometry, material, position, rotation);
    mesh.scale.set(...scale);
    return mesh;
  };

  const addZone = (zone, geometry, position, rotation = null, fallback = 0x73777c) => {
    const part = byZone.get(zone);
    const status = part ? twinStatus(part) : "Unmapped";
    const color = part ? twinColors[status] : fallback;
    const material = new THREE.MeshStandardMaterial({ color, metalness: 0.38, roughness: 0.48, transparent: true, opacity: part ? 0.96 : 0.48 });
    const mesh = add(geometry, material, position, rotation);
    mesh.userData = { zone, part, baseColor: color, status };
    selectable.push(mesh);
    return mesh;
  };

  // Structural shell: open-sided/cutaway so the drivetrain and cabin remain visible.
  addScaled(new THREE.SphereGeometry(1, 36, 18), shell, [0, 0.9, 0], [2.48, 0.62, 0.98]);
  addScaled(new THREE.SphereGeometry(1, 32, 16), glass, [-0.32, 1.48, 0], [1.28, 0.7, 0.84]);
  add(new THREE.BoxGeometry(4.55, 0.14, 1.62), shell, [0, 0.54, 0]);
  add(new THREE.BoxGeometry(0.13, 1.25, 0.13), shell, [0.8, 1.3, 0.75], [0, 0, -0.25]);
  add(new THREE.BoxGeometry(0.13, 1.25, 0.13), shell, [-1.35, 1.3, 0.75], [0, 0, 0.25]);
  add(new THREE.BoxGeometry(1.95, 0.78, 0.04), glass, [-0.3, 1.48, -0.77], [0, 0, 0]);
  add(new THREE.BoxGeometry(0.05, 0.72, 1.42), glass, [0.85, 1.46, 0], [0, 0, -0.28]);

  addZone("hood", new THREE.BoxGeometry(1.55, 0.11, 1.62), [1.42, 1.2, 0], [0, 0, 0.08], 0xb8bdc2);
  addZone("trunk", new THREE.BoxGeometry(1.0, 0.13, 1.62), [-1.92, 1.1, 0], [0, 0, -0.06], 0xb8bdc2);
  addZone("door-left", new THREE.BoxGeometry(1.55, 0.82, 0.08), [-0.25, 1.14, 0.88], null, 0xaeb3b8);
  addZone("door-right", new THREE.BoxGeometry(1.55, 0.82, 0.08), [-0.25, 1.14, -0.88], null, 0xaeb3b8);
  addZone("fender-left", new THREE.BoxGeometry(0.92, 0.7, 0.08), [1.55, 0.89, 0.89], null, 0xaeb3b8);
  addZone("fender-right", new THREE.BoxGeometry(0.92, 0.7, 0.08), [1.55, 0.89, -0.89], null, 0xaeb3b8);
  addZone("bumper-front", new THREE.BoxGeometry(0.25, 0.38, 1.68), [2.42, 0.72, 0], null, 0x9ea4aa);
  addZone("bumper-rear", new THREE.BoxGeometry(0.24, 0.36, 1.68), [-2.42, 0.72, 0], null, 0x9ea4aa);
  addZone("headlight-left", new THREE.BoxGeometry(0.26, 0.25, 0.52), [2.36, 1.02, 0.55], null, 0xdce8ef);
  addZone("headlight-right", new THREE.BoxGeometry(0.26, 0.25, 0.52), [2.36, 1.02, -0.55], null, 0xdce8ef);
  addZone("taillight-left", new THREE.BoxGeometry(0.2, 0.23, 0.44), [-2.34, 1.0, 0.59], null, 0x8f252d);
  addZone("taillight-right", new THREE.BoxGeometry(0.2, 0.23, 0.44), [-2.34, 1.0, -0.59], null, 0x8f252d);

  addZone("engine", new THREE.BoxGeometry(1.0, 0.68, 0.92), [1.18, 0.83, 0], null, 0xb8872d);
  const intake = add(new THREE.BoxGeometry(0.78, 0.18, 0.62), dark, [1.16, 1.24, 0]);
  intake.userData.ignoreRaycast = true;
  addZone("transmission", new THREE.CylinderGeometry(0.38, 0.25, 1.15, 16), [0.22, 0.72, 0], [0, 0, Math.PI / 2], 0x8f9498);
  addZone("cooling", new THREE.BoxGeometry(0.13, 0.72, 1.18), [1.93, 0.86, 0], null, 0x4f855f);
  addZone("front-axle", new THREE.BoxGeometry(0.18, 0.18, 1.95), [1.42, 0.45, 0], null, 0x4c9360);
  addZone("exhaust", new THREE.CylinderGeometry(0.09, 0.09, 3.2, 12), [-0.55, 0.42, -0.38], [0, 0, Math.PI / 2], 0x81878b);

  [[-0.55, 1.08, 0.42, "seat-left"], [-0.55, 1.08, -0.42, "seat-right"], [-1.28, 1.05, 0, "interior"]].forEach(([x, y, z, zone]) => {
    addZone(zone, new THREE.BoxGeometry(zone === "interior" ? 0.52 : 0.5, 0.85, zone === "interior" ? 1.18 : 0.48), [x, y, z], [0, 0, -0.08], 0x4f895c);
  });

  const wheelGeometry = new THREE.CylinderGeometry(0.43, 0.43, 0.3, 24);
  [[1.55, 0.48, 0.97, "wheel-front-left"], [1.55, 0.48, -0.97, "wheel-front-right"], [-1.55, 0.48, 0.97, "wheel-rear-left"], [-1.55, 0.48, -0.97, "wheel-rear-right"]]
    .forEach(([x, y, z, zone]) => addZone(zone, wheelGeometry, [x, y, z], [Math.PI / 2, 0, 0], 0x24272a));

  group.rotation.y = 0.12;
  return { group, selectable };
}

function Model3DViewer({ parts, selectedPartId, onSelectPart, modelUrl, modelLabel }) {
  const containerRef = useRef(null);
  const viewerRef = useRef(null);
  const meshesRef = useRef([]);
  const dragRef = useRef(null);
  const [loadError, setLoadError] = useState(false);
  const [modelState, setModelState] = useState(modelUrl ? "loading" : "procedural");

  useEffect(() => {
    const container = containerRef.current;
    if (!container) return undefined;

    let cancelled = false;
    let cleanup = () => {};

    setLoadError(false);
    setModelState(modelUrl ? "loading" : "procedural");

    Promise.all([loadThree(), modelUrl ? loadGltfLoader() : Promise.resolve(null)]).then(([THREE, loaderModule]) => {
      if (cancelled) return;

      const width = container.clientWidth || 320;
      const height = Math.max(460, container.clientHeight || 0);
      const scene = new THREE.Scene();
      const camera = new THREE.PerspectiveCamera(38, width / height, 0.1, 100);
      camera.position.set(5.8, 3.6, 6.8);
      camera.lookAt(0, 0.95, 0);

      const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
      renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
      renderer.setSize(width, height, false);
      renderer.shadowMap.enabled = true;
      renderer.shadowMap.type = THREE.PCFSoftShadowMap;
      container.appendChild(renderer.domElement);

      scene.add(new THREE.HemisphereLight(0xe8f2ff, 0x191b1f, 1.15));
      const directional = new THREE.DirectionalLight(0xffffff, 1.7);
      directional.position.set(4, 7, 5);
      directional.castShadow = true;
      scene.add(directional);
      const rim = new THREE.DirectionalLight(0x7dde91, 0.75);
      rim.position.set(-5, 2, -4);
      scene.add(rim);

      const built = buildCarGroup(THREE, parts);
      const carGroup = modelUrl ? new THREE.Group() : built.group;
      meshesRef.current = built.selectable;

      if (modelUrl) {
        built.selectable.forEach((mesh) => {
          mesh.material.transparent = true;
          mesh.material.opacity = 0.12;
          mesh.material.depthWrite = false;
          carGroup.add(mesh);
        });

        const loader = new loaderModule.GLTFLoader();
        loader.load(modelUrl, (gltf) => {
          if (cancelled) return;
          const aiModel = gltf.scene;
          const bounds = new THREE.Box3().setFromObject(aiModel);
          const size = bounds.getSize(new THREE.Vector3());
          const scale = 5.15 / Math.max(size.x, size.y, size.z, 0.001);
          aiModel.scale.setScalar(scale);
          aiModel.updateMatrixWorld(true);

          const normalizedBounds = new THREE.Box3().setFromObject(aiModel);
          const center = normalizedBounds.getCenter(new THREE.Vector3());
          aiModel.position.set(-center.x, 0.12 - normalizedBounds.min.y, -center.z);
          aiModel.rotation.y = -0.08;
          aiModel.traverse((object) => {
            if (!object.isMesh) return;
            object.castShadow = true;
            object.receiveShadow = true;
            if (object.material) {
              object.material.roughness = Math.min(object.material.roughness ?? 0.7, 0.72);
              object.material.needsUpdate = true;
            }
          });
          carGroup.add(aiModel);
          setModelState("ready");
        }, undefined, () => {
          if (!cancelled) {
            setModelState("fallback");
            built.group.children.slice().forEach((child) => carGroup.add(child));
          }
        });
      } else {
        setModelState("procedural");
      }
      scene.add(carGroup);

      const floor = new THREE.Mesh(
        new THREE.CircleGeometry(4.25, 64),
        new THREE.MeshStandardMaterial({ color: 0x141618, roughness: 0.88, transparent: true, opacity: 0.72 })
      );
      floor.rotation.x = -Math.PI / 2;
      floor.position.y = 0.02;
      floor.receiveShadow = true;
      scene.add(floor);

      let autoRotate = false;
      let frameId = null;
      const animate = () => {
        if (autoRotate) carGroup.rotation.y += 0.004;
        renderer.render(scene, camera);
        frameId = requestAnimationFrame(animate);
      };
      animate();

      const onPointerDown = (event) => {
        autoRotate = false;
        dragRef.current = { startX: event.clientX, startY: event.clientY, startRotationY: carGroup.rotation.y, startRotationX: carGroup.rotation.x, moved: false };
      };
      const onPointerMove = (event) => {
        if (!dragRef.current) return;
        const deltaX = event.clientX - dragRef.current.startX;
        const deltaY = event.clientY - dragRef.current.startY;
        if (Math.abs(deltaX) + Math.abs(deltaY) > 5) dragRef.current.moved = true;
        carGroup.rotation.y = dragRef.current.startRotationY + deltaX * 0.009;
        carGroup.rotation.x = Math.max(-0.32, Math.min(0.22, dragRef.current.startRotationX + deltaY * 0.004));
      };
      const raycaster = new THREE.Raycaster();
      const pointer = new THREE.Vector2();
      const onPointerUp = (event) => {
        const drag = dragRef.current;
        dragRef.current = null;
        if (!drag || drag.moved) return;
        const rect = renderer.domElement.getBoundingClientRect();
        pointer.x = ((event.clientX - rect.left) / rect.width) * 2 - 1;
        pointer.y = -((event.clientY - rect.top) / rect.height) * 2 + 1;
        raycaster.setFromCamera(pointer, camera);
        const hit = raycaster.intersectObjects(meshesRef.current, false)[0];
        if (hit?.object?.userData?.part) onSelectPart(hit.object.userData.part);
      };
      const onWheel = (event) => {
        event.preventDefault();
        camera.position.multiplyScalar(event.deltaY > 0 ? 1.08 : 0.92);
        const distance = camera.position.length();
        if (distance < 5.8) camera.position.multiplyScalar(5.8 / distance);
        if (distance > 12) camera.position.multiplyScalar(12 / distance);
      };

      const resizeObserver = new ResizeObserver(() => {
        const nextWidth = container.clientWidth || width;
        const nextHeight = Math.max(460, container.clientHeight || height);
        camera.aspect = nextWidth / nextHeight;
        camera.updateProjectionMatrix();
        renderer.setSize(nextWidth, nextHeight, false);
      });
      resizeObserver.observe(container);

      viewerRef.current = {
        reset: () => { carGroup.rotation.set(0, 0.12, 0); camera.position.set(5.8, 3.6, 6.8); camera.lookAt(0, 0.95, 0); },
        zoom: (factor) => camera.position.multiplyScalar(factor),
        spin: () => { autoRotate = !autoRotate; }
      };

      renderer.domElement.addEventListener("pointerdown", onPointerDown);
      renderer.domElement.addEventListener("wheel", onWheel, { passive: false });
      window.addEventListener("pointermove", onPointerMove);
      window.addEventListener("pointerup", onPointerUp);

      cleanup = () => {
        cancelAnimationFrame(frameId);
        renderer.domElement.removeEventListener("pointerdown", onPointerDown);
        renderer.domElement.removeEventListener("wheel", onWheel);
        window.removeEventListener("pointermove", onPointerMove);
        window.removeEventListener("pointerup", onPointerUp);
        resizeObserver.disconnect();
        meshesRef.current = [];
        viewerRef.current = null;
        scene.traverse((object) => {
          object.geometry?.dispose?.();
          if (Array.isArray(object.material)) object.material.forEach((material) => material.dispose());
          else object.material?.dispose?.();
        });
        renderer.dispose();
        if (renderer.domElement.parentNode === container) container.removeChild(renderer.domElement);
      };
    }).catch(() => {
      if (!cancelled) setLoadError(true);
    });

    return () => {
      cancelled = true;
      cleanup();
    };
  }, [parts, onSelectPart, modelUrl]);

  useEffect(() => {
    meshesRef.current.forEach((mesh) => {
      const selected = String(read(mesh.userData.part, "partId")) === String(selectedPartId);
      mesh.material.color?.setHex(selected ? 0xf5f1df : mesh.userData.baseColor);
      mesh.material.emissive?.setHex(selected ? 0x7a311d : 0x000000);
      if ("emissiveIntensity" in mesh.material) mesh.material.emissiveIntensity = selected ? 0.85 : 0;
      mesh.material.opacity = selected ? 0.92 : (modelUrl ? 0.12 : 0.96);
    });
  }, [selectedPartId, modelUrl]);

  if (loadError) {
    return h("div", { className: "model3d-viewer" },
      h("p", { className: "empty-state" }, "The 3D viewer could not be loaded. Photos are still available above.")
    );
  }

  return h("div", { className: "model3d-viewer twin-model-viewer" },
    h("div", { className: "twin-viewer-tools" },
      h("button", { type: "button", title: "Zoom in", onClick: () => viewerRef.current?.zoom(0.86) }, "+"),
      h("button", { type: "button", title: "Zoom out", onClick: () => viewerRef.current?.zoom(1.14) }, "−"),
      h("button", { type: "button", title: "Reset view", onClick: () => viewerRef.current?.reset() }, "↺"),
      h("button", { type: "button", title: "Toggle rotation", onClick: () => viewerRef.current?.spin() }, "360°")
    ),
    h("div", { className: "model3d-canvas twin-model-canvas", ref: containerRef }),
    modelUrl && h("div", { className: `twin-ai-model-badge ${modelState}` },
      modelState === "loading" ? "Generating view…" : `${modelLabel || "AI reconstructed vehicle"} · ${modelState === "ready" ? "GLB" : "fallback"}`
    ),
    h("div", { className: "twin-viewer-hint" }, modelUrl
      ? "AI-reconstructed exterior · Drag to rotate · Click a component overlay"
      : "Drag to rotate · Scroll to zoom · Click a colored component")
  );
}

export function CarTwinWorkspaceView({ api }) {
  const [usedCars, setUsedCars] = useState([]);
  const [filter, setFilter] = useState("");
  const [selectedCarId, setSelectedCarId] = useState(() => window.sessionStorage.getItem(selectedCarStorageKey) || "");
  const [twin, setTwin] = useState(null);
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [isTwinLoading, setIsTwinLoading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [eventForm, setEventForm] = useState({ eventType: "Note", mileage: "", condition: "", location: "", note: "" });
  const [spinImages, setSpinImages] = useState([]);
  const [selectedPartId, setSelectedPartId] = useState("");

  const loadCars = useCallback(async () => {
    setIsLoading(true);
    setStatus("Loading vehicle digital twin workspace...");
    try {
      const nextCars = asRows(await api.list("/api/usedcars"));
      setUsedCars(nextCars);
      setSelectedCarId((current) => {
        if (nextCars.some((car) => String(read(car, "id")) === String(current))) return String(current);
        const bestId = nextCars[0] ? String(read(nextCars[0], "id")) : "";
        if (bestId) window.sessionStorage.setItem(selectedCarStorageKey, bestId);
        return bestId;
      });
      setStatus("Choose a vehicle to inspect its digital twin.");
    } catch (error) {
      setUsedCars([]);
      setStatus(error.message || "Could not load the vehicle list.");
    } finally {
      setIsLoading(false);
    }
  }, [api]);

  useEffect(() => { loadCars(); }, [loadCars]);

  const loadTwin = useCallback(async () => {
    if (!selectedCarId) {
      setTwin(null);
      return;
    }
    setIsTwinLoading(true);
    try {
      setTwin(await api.get(`/api/usedcars/${selectedCarId}/twin`));
    } catch (error) {
      setTwin(null);
      setStatus(error.message || "Could not load this vehicle's digital twin.");
    } finally {
      setIsTwinLoading(false);
    }
  }, [api, selectedCarId]);

  useEffect(() => { loadTwin(); }, [loadTwin]);

  useEffect(() => {
    if (!selectedCarId) {
      setSpinImages([]);
      return;
    }
    let cancelled = false;
    api.get(`/api/usedcars/${selectedCarId}/images`)
      .then((result) => {
        if (cancelled) return;
        const rows = asRows(result);
        const uploadOrder = [...rows].sort((a, b) => new Date(read(a, "createdAt")) - new Date(read(b, "createdAt")));
        setSpinImages(uploadOrder);
      })
      .catch(() => { if (!cancelled) setSpinImages([]); });
    return () => { cancelled = true; };
  }, [api, selectedCarId]);

  const visibleCars = useMemo(() => {
    const query = filter.trim().toLowerCase();
    if (!query) return usedCars;
    return usedCars.filter((car) =>
      [read(car, "car"), read(car, "barcode"), read(car, "location")]
        .some((value) => String(value || "").toLowerCase().includes(query))
    );
  }, [filter, usedCars]);
  const displayedCars = useMemo(() => visibleCars.slice(0, 120), [visibleCars]);

  const chooseCar = useCallback((car) => {
    const id = String(read(car, "id"));
    setSelectedCarId(id);
    window.sessionStorage.setItem(selectedCarStorageKey, id);
    setStatus(`${carTitle(car)} selected.`);
  }, []);

  const updateEventField = useCallback((field, value) => {
    setEventForm((current) => ({ ...current, [field]: value }));
  }, []);

  const selectTwinPart = useCallback((part) => {
    setSelectedPartId(String(read(part, "partId") || ""));
  }, []);

  const submitEvent = useCallback(async (e) => {
    e.preventDefault();
    if (!selectedCarId) return;
    setIsSubmitting(true);
    setStatus("Recording state event...");
    try {
      await api.post(`/api/usedcars/${selectedCarId}/state-events`, {
        eventType: eventForm.eventType,
        mileage: eventForm.mileage === "" ? null : Number(eventForm.mileage),
        condition: eventForm.condition || null,
        location: eventForm.location || null,
        note: eventForm.note || null
      });
      setEventForm({ eventType: "Note", mileage: "", condition: "", location: "", note: "" });
      setStatus("State event recorded.");
      await loadTwin();
    } catch (error) {
      setStatus(error.message || "Could not record the state event.");
    } finally {
      setIsSubmitting(false);
    }
  }, [api, eventForm, loadTwin, selectedCarId]);

  const car = twin?.car || null;
  const parts = asRows(twin?.parts);
  const timeline = asRows(twin?.timeline);
  const wholesaleSale = twin?.wholesaleSale || null;
  const selectedPart = parts.find((part) => String(read(part, "partId")) === String(selectedPartId)) || parts[0] || null;
  const statusCounts = parts.reduce((counts, part) => {
    const key = twinStatus(part);
    counts[key] = (counts[key] || 0) + 1;
    return counts;
  }, {});
  const teardownTarget = Math.max(24, parts.length);
  const teardownProgress = Math.min(100, Math.round((parts.length / teardownTarget) * 100));
  const listedValue = parts.reduce((sum, part) => sum + Number(read(part, "marketValue") || read(part, "salePrice") || 0), 0);
  const realizedValue = parts.reduce((sum, part) => sum + Number(read(part, "soldAmountBase") || 0), 0);
  const availableValue = parts
    .filter((part) => twinStatus(part) === "Available")
    .reduce((sum, part) => sum + Number(read(part, "marketValue") || read(part, "salePrice") || 0), 0);
  const mappedCount = parts.filter((part) => read(part, "twinZone") && read(part, "twinZone") !== "other").length;

  return h("section", { className: "screen twin-screen" },
    h(PageHeader, {
      kicker: "Vehicle digital twin",
      title: "Digital Twin",
      subtitle: "A live, component-aware view of every donor vehicle and harvested part.",
      action: h("button", { className: "secondary-button", type: "button", onClick: loadCars, disabled: isLoading },
        isLoading ? "Loading" : "Refresh"
      )
    }),
    h(StatusLine, { status }),
    h("div", { className: "twin-sync-strip" },
      h("span", null, "Digital Twin Status: ", h("b", null, car ? "High-Fidelity Sync Active" : "Awaiting Vehicle")),
      h("span", null, "Inventory Link: ", h("b", null, car ? "LIVE" : "IDLE")),
      h("span", null, "Component Mapping: ", h("b", null, `${mappedCount}/${parts.length || 0}`))
    ),
    h("section", { className: "twin-workspace-grid" },
      h("aside", { className: "twin-panel twin-vehicle-rail" },
        h("div", { className: "passport-admin-panel-heading" },
          h("div", null,
            h("span", null, "Inventory"),
            h("h3", null, "Choose a vehicle")
          ),
          h("b", null, visibleCars.length)
        ),
        h("input", {
          value: filter,
          onChange: (event) => setFilter(event.target.value),
          placeholder: "Search vehicle, barcode, location"
        }),
        h("div", { className: "twin-vehicle-list" },
          displayedCars.map((carRow) => {
            const id = String(read(carRow, "id"));
            const isActive = id === String(selectedCarId);
            return h("button", {
              className: isActive ? "twin-vehicle-card active" : "twin-vehicle-card",
              key: id,
              type: "button",
              onClick: () => chooseCar(carRow)
            },
              h("span", null, read(carRow, "barcode") || `#${id}`),
              h("strong", null, carTitle(carRow)),
              h("small", null, read(carRow, "isWholesaleSold") ? "Sold wholesale" : (read(carRow, "location") || "Location not recorded"))
            );
          }),
          visibleCars.length > displayedCars.length && h("p", { className: "passport-admin-list-note" },
            `Showing the first ${displayedCars.length} vehicles. Refine your search to find a specific twin.`
          ),
          visibleCars.length === 0 && h("p", { className: "empty-state" }, "No vehicles match this search.")
        )
      ),
      h("section", { className: "twin-panel twin-stage" },
        isTwinLoading
          ? h("p", { className: "empty-state" }, "Loading digital twin...")
          : car
            ? h("div", { className: "twin-stage-content" },
              h("header", { className: "twin-stage-heading" },
                h("div", null,
                  h("span", null, read(car, "barcode") || `DONOR #${read(car, "id")}`),
                  h("h3", null, carTitle(car))
                ),
                h("div", { className: "twin-stage-badges" },
                  h("b", null, wholesaleSale ? "Sold" : (read(car, "isReceived") ? "Dismantling" : "In transit")),
                  h("span", null, read(car, "location") || "Location pending")
                )
              ),
              h(Model3DViewer, {
                parts,
                selectedPartId: read(selectedPart, "partId"),
                onSelectPart: selectTwinPart,
                modelUrl: String(read(car, "barcode")) === "UC-1" ? "/assets/vehicles/uc-1-e92-335i-ai.glb" : "",
                modelLabel: "UC-1 E92 335i AI twin"
              }),
              selectedPart && h("article", { className: `twin-part-inspector tone-${twinStatus(selectedPart).toLowerCase()}` },
                read(selectedPart, "imageUrl")
                  ? h("img", { src: read(selectedPart, "imageUrl"), alt: read(selectedPart, "name") })
                  : h("div", { className: "twin-part-image-placeholder" }, "PART"),
                h("div", { className: "twin-part-inspector-copy" },
                  h("span", null, `DIGITAL TWIN · ${read(selectedPart, "internalCode")}`),
                  h("h4", null, read(selectedPart, "name")),
                  h("p", null, read(selectedPart, "oemNumber") ? `OEM ${read(selectedPart, "oemNumber")}` : (read(selectedPart, "categoryName") || "Mapped inventory component"))
                ),
                h("dl", null,
                  h("div", null, h("dt", null, "Status"), h("dd", null, twinStatus(selectedPart))),
                  h("div", null, h("dt", null, "Location"), h("dd", null, read(selectedPart, "storageLocation") || read(car, "location") || "Not assigned")),
                  h("div", null, h("dt", null, "Market value"), h("dd", null, money(read(selectedPart, "marketValue") || read(selectedPart, "salePrice")))),
                  h("div", null, h("dt", null, "Available"), h("dd", null, String(read(selectedPart, "availableQuantity") ?? read(selectedPart, "remainingQuantity") ?? 0)))
                )
              ),
              h("div", { className: "twin-stage-legend" },
                ["Available", "Harvested", "Reserved", "Sold", "Damaged"].map((label) => h("span", { key: label },
                  h("i", { className: `twin-status-dot status-${label.toLowerCase()}` }), label
                ))
              ),
              h("div", { className: "twin-stage-summary" },
                h(DetailTile, { label: "Vehicle cost", value: money(read(car, "priceBase")) }),
                h(DetailTile, { label: "Harvested value", value: money(listedValue) }),
                h(DetailTile, { label: "Realized sales", value: money(realizedValue) }),
                h(DetailTile, { label: "Images", value: String(twin.imageCount ?? 0) })
              )
            )
            : h("p", { className: "empty-state" }, "Choose a vehicle to view its digital twin.")
      ),
      h("aside", { className: "twin-insights" },
        h("h3", null, "Harvesting & Market Insights"),
        h("article", { className: "twin-insight-card twin-progress-card" },
          h("header", null, h("strong", null, "Teardown Progress"), h("span", null, `${parts.length}/${teardownTarget}`)),
          h("div", { className: "twin-progress-ring", style: { "--twin-progress": `${teardownProgress * 3.6}deg` } },
            h("b", null, `${teardownProgress}%`)
          ),
          h("small", null, "Based on the standard 24-component recovery target")
        ),
        h("article", { className: "twin-insight-card" },
          h("header", null, h("strong", null, "Harvested Components"), h("span", null, parts.length)),
          parts.length === 0
            ? h("p", { className: "empty-state" }, "No harvested components yet.")
            : h("div", { className: "twin-component-list" }, parts.slice(0, 12).map((part) => h("button", {
              type: "button",
              className: String(read(part, "partId")) === String(read(selectedPart, "partId")) ? "active" : "",
              key: read(part, "partId"),
              onClick: () => selectTwinPart(part)
            },
              h("span", null, read(part, "name")),
              h("b", { className: `status-${twinStatus(part).toLowerCase()}` }, twinStatus(part))
            )))
        ),
        h("article", { className: "twin-insight-card twin-market-card" },
          h("header", null, h("strong", null, "Recovery Value"), h("span", null, money(listedValue))),
          h("div", { className: "twin-market-metric" }, h("span", null, "Available inventory"), h("b", null, money(availableValue))),
          h("div", { className: "twin-market-bar" }, h("i", { style: { width: `${listedValue > 0 ? Math.min(100, (availableValue / listedValue) * 100) : 0}%` } })),
          h("div", { className: "twin-market-metric" }, h("span", null, "Realized sales"), h("b", null, money(realizedValue))),
          h("div", { className: "twin-market-bar sold" }, h("i", { style: { width: `${listedValue > 0 ? Math.min(100, (realizedValue / listedValue) * 100) : 0}%` } }))
        ),
        h("article", { className: "twin-insight-card twin-status-grid" },
          ["Available", "Harvested", "Reserved", "Sold", "Damaged"].map((label) => h("div", { key: label },
            h("span", null, label), h("b", null, statusCounts[label] || 0)
          ))
        )
      )
    ),
    car && h("section", { className: "twin-operations-grid" },
      h("article", { className: "twin-panel twin-photo-panel" },
        h("h3", null, "Vehicle Walk-around"),
        h(SpinViewer, { images: spinImages })
      ),
      h("article", { className: "twin-panel twin-timeline-panel" },
        h("h3", null, "Twin Timeline"),
        h(TimelineView, { events: timeline })
      ),
      h("form", { className: "twin-panel twin-event-form", onSubmit: submitEvent },
        h("h3", null, "Record State Event"),
        h("div", { className: "twin-event-fields" },
          h("label", null, "Event type", h("select", { value: eventForm.eventType, onChange: (e) => updateEventField("eventType", e.target.value) }, eventTypes.map((type) => h("option", { key: type, value: type }, eventTypeLabels[type])))),
          h("label", null, "Mileage (km)", h("input", { type: "number", min: "0", value: eventForm.mileage, onChange: (e) => updateEventField("mileage", e.target.value) })),
          h("label", null, "Condition", h("input", { value: eventForm.condition, onChange: (e) => updateEventField("condition", e.target.value) })),
          h("label", null, "Location", h("input", { value: eventForm.location, onChange: (e) => updateEventField("location", e.target.value) })),
          h("label", { className: "wide" }, "Note", h("input", { value: eventForm.note, onChange: (e) => updateEventField("note", e.target.value) }))
        ),
        h("button", { className: "primary-button", type: "submit", disabled: isSubmitting }, isSubmitting ? "Saving..." : "Add event")
      )
    )
  );
}
