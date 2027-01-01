import * as THREE from "three";
import { GLTFLoader } from "./Libraries/three/loaders/GLTFLoader.js";

const IDLE_FRAMING = { zoom: 0.86, x: 0.07, y: 0.035 };
const FRONT_FRAMING = { zoom: 0.98, x: 0.08127, y: 0.00896 };
const AMBIENT_COLOR = [0.2542, 0.2232, 0.5];
const AMBIENT_INTENSITY = 0.24 * Math.PI;
const JAM_COLOR = new THREE.Color(0.85, 0.03, 0.04);
const JAM_COLOR_SECONDS = 0.5;
const GLOW_COLOR = new THREE.Color(1, 0.05, 0.05);
const DOOR_GLOW = { emission: 0.75, lightIntensity: 1, lightPosition: [0, 0, -0.32], floorOpacity: 0.6 };
const FAN_GLOW = { emission: 0.6, lightIntensity: 0.3, lightPosition: [0, 0, -0.2], floorOpacity: 0.5 };
const FLOOR_GLOW_SIZE = [2.1, 1.5];
const FLOOR_GLOW_POSITION = [0, 0.004, -0.55];
const SHADOW_COLOR = 0x05060a;
const SHADOW_OPACITY = 0.55;
const MAXIMUM_PIXEL_RATIO = 2;
const MAXIMUM_FRAME_SECONDS = 0.1;

const TURN_SECONDS = 0.9;
const FAST_DOOR_SECONDS = 1.6;
const EXPECTED_DOOR_SECONDS = { Opening: 7, Closing: 16 };
const UNCONFIRMED_DOOR_LIMIT = 0.96;
const FAN_START_SECONDS = 1.8;
const FAN_STOP_SECONDS = 1.6;
const FAN_JAM_SECONDS = 0.25;
const FAN_TURNS_PER_SECOND = 1.6;
const DOOR_WAITS_ABOVE_FAN_SPEED = 0.25;
const HOLD_SECONDS = 1.8;
const CONTINUED_VIEW_MILLISECONDS = 2000;

const WIND_RADIUS = 0.013;
const WIND_SIDES = 7;
const WIND_POINTS = 64;
const WIND_SECONDS = 3.4;
const WIND_LENGTH = 0.2;

const views = new Map();
let stagePromise = null;
let isFrameRequested = false;
let lastFrameTime = null;

function moveTowards(value, target, step) {
    return Math.abs(target - value) <= step ? target : value + Math.sign(target - value) * step;
}

function createWind(curves, material) {
    const positions = [];
    const centers = [];
    const progress = [];
    const offsets = [];
    const indices = [];

    curves.forEach((curve, curveIndex) => {
        const points = Array.from({ length: WIND_POINTS }, (_, index) => new THREE.Vector3().fromArray(curve, index * 3));
        const path = new THREE.CatmullRomCurve3(points);
        const tube = new THREE.TubeGeometry(path, WIND_POINTS - 1, WIND_RADIUS, WIND_SIDES, false);
        const firstVertex = positions.length / 3;
        const center = new THREE.Vector3();

        positions.push(...tube.attributes.position.array);
        indices.push(...Array.from(tube.index.array, (index) => index + firstVertex));

        for (let ring = 0; ring < WIND_POINTS; ring++) {
            path.getPointAt(ring / (WIND_POINTS - 1), center);

            for (let side = 0; side <= WIND_SIDES; side++) {
                centers.push(center.x, center.y, center.z);
                progress.push(ring / (WIND_POINTS - 1));
                offsets.push((curveIndex * 0.618) % 1);
            }
        }

        tube.dispose();
    });

    const geometry = new THREE.BufferGeometry();
    geometry.setAttribute("position", new THREE.Float32BufferAttribute(positions, 3));
    geometry.setAttribute("center", new THREE.Float32BufferAttribute(centers, 3));
    geometry.setAttribute("progress", new THREE.Float32BufferAttribute(progress, 1));
    geometry.setAttribute("offset", new THREE.Float32BufferAttribute(offsets, 1));
    geometry.setIndex(indices);
    geometry.computeVertexNormals();

    const wind = new THREE.Mesh(geometry, material);
    wind.name = "Wind";
    wind.frustumCulled = false;

    return wind;
}

function createWindMaterial(accent, uniforms) {
    const material = accent.clone();

    material.onBeforeCompile = (shader) => {
        Object.assign(shader.uniforms, uniforms);
        shader.vertexShader = `
            attribute vec3 center;
            attribute float progress;
            attribute float offset;
            uniform float windTime;
            uniform float windStrength;
            uniform float windReversal;
            ${shader.vertexShader}`.replace("#include <begin_vertex>", `
            float windHead = fract(windTime + offset) * ${(1 + WIND_LENGTH).toFixed(3)};
            float windProgress = mix(progress, 1.0 - progress, windReversal);
            float windPosition = (windHead - windProgress) / ${WIND_LENGTH.toFixed(3)};
            float windWidth = sqrt(clamp(min(windPosition, 1.0 - windPosition) * 9.0, 0.0, 1.0));
            vec3 transformed = center + (position - center) * windWidth * windStrength;`);
    };

    return material;
}

function createCamera(source) {
    const camera = new THREE.PerspectiveCamera(source.fov, 1, 1, 20);
    camera.position.copy(source.position);
    camera.quaternion.copy(source.quaternion);

    return camera;
}

function frameCamera(camera, turn) {
    const blend = (name) => THREE.MathUtils.lerp(IDLE_FRAMING[name], FRONT_FRAMING[name], THREE.MathUtils.smoothstep(turn, 0, 1));

    camera.zoom = blend("zoom");
    camera.updateProjectionMatrix();
    camera.projectionMatrix.elements[8] = 2 * blend("x");
    camera.projectionMatrix.elements[9] = 2 * blend("y");
    camera.projectionMatrixInverse.copy(camera.projectionMatrix).invert();
}

function createJammablePart(part, light, glow) {
    const materials = [];

    part.traverse((node) => {
        if (node.isMesh) {
            node.material = node.material.clone();
            materials.push({ material: node.material, color: node.material.color.clone() });
        }
    });

    return { materials, light, glow, redness: 0 };
}

function paintPart(part, redness) {
    part.redness = redness;

    for (const { material, color } of part.materials) {
        material.color.lerpColors(color, JAM_COLOR, redness);
        material.emissive.copy(GLOW_COLOR).multiplyScalar(part.glow.emission * redness);
    }

    part.light.intensity = part.glow.lightIntensity * redness;
}

function createFloorGlow() {
    const canvas = document.createElement("canvas");
    canvas.width = canvas.height = 128;

    const context = canvas.getContext("2d");
    const gradient = context.createRadialGradient(64, 64, 0, 64, 64, 64);

    for (let step = 0; step <= 8; step++) {
        gradient.addColorStop(step / 8, `rgba(255, 255, 255, ${(1 - step / 8) ** 2})`);
    }

    context.fillStyle = gradient;
    context.fillRect(0, 0, 128, 128);

    const material = new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(canvas), color: GLOW_COLOR, transparent: true, depthWrite: false, opacity: 0 });
    const glow = new THREE.Mesh(new THREE.PlaneGeometry(...FLOOR_GLOW_SIZE), material);
    glow.name = "Floor Glow";
    glow.rotation.x = -Math.PI / 2;
    glow.position.set(...FLOOR_GLOW_POSITION);

    return glow;
}

function createJamLight(name, glow) {
    const light = new THREE.PointLight(GLOW_COLOR, 0);
    light.name = name;
    light.position.set(...glow.lightPosition);

    return light;
}

function addShadow(light) {
    light.castShadow = true;
    light.shadow.mapSize.set(1024, 1024);
    light.shadow.radius = 12;
    light.shadow.blurSamples = 20;
    light.shadow.bias = -0.0006;
    light.shadow.normalBias = 0.012;
    Object.assign(light.shadow.camera, { left: -1.4, right: 1.4, top: 1.4, bottom: -1.4, near: 0.5, far: 9 });
}

function getDoorTrack(clip) {
    return clip.tracks.find((track) => track.name === "Door.position");
}

function findDoorProgress(openClip, jamClip) {
    const { times, values } = getDoorTrack(openClip);
    const jammedHeight = getDoorTrack(jamClip).values[1];
    const next = times.findIndex((_, index) => values[index * 3 + 1] >= jammedHeight);

    if (next <= 0) {
        return next === 0 ? 0 : 1;
    }

    const height = values[next * 3 + 1];
    const previousHeight = values[next * 3 - 2];
    const time = THREE.MathUtils.mapLinear(jammedHeight, previousHeight, height, times[next - 1], times[next]);

    return time / openClip.duration;
}

function createClips(animations) {
    const clips = Object.fromEntries(animations.map((clip) => [clip.name, clip.clone()]));
    const jammedDoor = {
        opening: findDoorProgress(clips["Open Door"], clips["Door Jammed Opening"]),
        closing: findDoorProgress(clips["Open Door"], clips["Door Jammed Closing"])
    };

    for (const name of ["Door Jammed Opening", "Door Jammed Closing", "Fan Jammed"]) {
        THREE.AnimationUtils.makeClipAdditive(clips[name]);
    }

    return { clips, jammedDoor };
}

async function createStage(modelUrl) {
    const renderer = new THREE.WebGLRenderer({ alpha: true, antialias: true });
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.VSMShadowMap;
    renderer.setPixelRatio(1);

    const { scene: source, animations } = await new GLTFLoader().loadAsync(modelUrl);
    const scene = new THREE.Scene();
    const model = source.getObjectByName("Vent_Fan");
    const camera = createCamera(source.getObjectByProperty("isPerspectiveCamera", true));

    source.updateMatrixWorld(true);

    const lights = [];
    source.traverse((node) => node.isDirectionalLight && lights.push(node));

    for (const sourceLight of lights) {
        const light = new THREE.DirectionalLight(sourceLight.color, sourceLight.intensity);
        light.position.copy(sourceLight.getWorldDirection(new THREE.Vector3())).multiplyScalar(4).add(new THREE.Vector3(0, 0.5, 0));
        light.target.position.set(0, 0.5, 0);
        scene.add(light, light.target);

        if (sourceLight.name.includes("Key")) {
            addShadow(light);
        }
    }

    scene.add(new THREE.AmbientLight(new THREE.Color(...AMBIENT_COLOR), AMBIENT_INTENSITY));

    const floor = new THREE.Mesh(new THREE.PlaneGeometry(8, 8), new THREE.ShadowMaterial({ color: SHADOW_COLOR, opacity: SHADOW_OPACITY }));
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    scene.add(floor);

    let accent = null;
    model.traverse((node) => {
        if (node.isMesh) {
            node.castShadow = true;
            node.receiveShadow = true;
            node.material.side = THREE.FrontSide;
            accent = node.material.name === "Accent" ? node.material : accent;
        }
    });

    const windUniforms = { windTime: { value: 0 }, windStrength: { value: 0 }, windReversal: { value: 0 } };
    model.add(createWind(JSON.parse(model.userData.wind), createWindMaterial(accent, windUniforms)));

    const fanLight = createJamLight("Fan Light", FAN_GLOW);
    fanLight.position.add(model.getObjectByName("Fan_Unit").position);
    model.add(fanLight);
    model.getObjectByName("Door").add(createJamLight("Door Light", DOOR_GLOW));
    model.add(createFloorGlow());

    return { renderer, scene, camera, model, windUniforms, ...createClips(animations) };
}

class VentFanView {
    constructor(stage, state) {
        this.stage = stage;
        this.model = stage.model.clone();
        this.wind = this.model.getObjectByName("Wind");
        this.fanUnit = this.model.getObjectByName("Fan_Unit");
        this.doorPart = createJammablePart(this.model.getObjectByName("Door"), this.model.getObjectByName("Door Light"), DOOR_GLOW);
        this.fanPart = createJammablePart(this.model.getObjectByName("Fan"), this.model.getObjectByName("Fan Light"), FAN_GLOW);
        this.floorGlow = this.model.getObjectByName("Floor Glow");
        this.mixer = new THREE.AnimationMixer(this.model);
        this.actions = Object.fromEntries(Object.entries(stage.clips).map(([name, clip]) => [name, this.mixer.clipAction(clip).play()]));
        this.canvas = null;
        this.context = null;
        this.isVisible = true;
        this.needsFrame = true;
        this.turn = 0;
        this.door = 0;
        this.fanSpeed = 0;
        this.fanTurns = 0;
        this.windTime = 0;
        this.hold = 0;
        this.movementSeconds = 0;
        this.lastFrameAt = -Infinity;

        for (const name of ["Turn To Front", "Open Door", "Run Fan"]) {
            this.actions[name].paused = true;
        }

        this.observer = new IntersectionObserver(([entry]) => {
            this.isVisible = entry.isIntersecting;
            this.needsFrame = true;
            requestFrame();
        });

        this.show(state);
    }

    get isJammed() {
        return this.state.isDoorJammed || this.state.isFanJammed;
    }

    get doorRednessTarget() {
        return this.state.isDoorJammed && !this.state.isOffline ? 1 : 0;
    }

    get fanRednessTarget() {
        return this.state.isFanJammed && !this.state.isOffline ? 1 : 0;
    }

    get isDoorMoving() {
        return this.state.doorState in EXPECTED_DOOR_SECONDS;
    }

    get doorTarget() {
        if (this.state.isDoorJammed) {
            return this.state.isLimitSwitchEngaged ? this.stage.jammedDoor.opening : this.stage.jammedDoor.closing;
        }

        if (this.isDoorMoving) {
            const progress = Math.min(UNCONFIRMED_DOOR_LIMIT, this.movementSeconds / EXPECTED_DOOR_SECONDS[this.state.doorState]);
            return this.state.doorState === "Opening" ? Math.max(progress, this.doorBeforeMovement) : Math.min(1 - progress, this.doorBeforeMovement);
        }

        return { Open: 1, Closed: 0 }[this.state.doorState] ?? this.door;
    }

    get fanTarget() {
        return this.state.isFanRunning && !this.state.isFanJammed && !this.state.isOffline ? 1 : 0;
    }

    attach(canvas) {
        this.detach();
        this.canvas = canvas;
        this.context = canvas.getContext("2d");
        this.isVisible = true;
        this.needsFrame = true;
        this.observer.observe(canvas);
    }

    detach() {
        this.observer.disconnect();
        this.canvas = null;
        this.context = null;
    }

    show(state) {
        this.state = state;
        this.doorBeforeMovement = state.doorState === "Closing" ? 1 : 0;
        this.door = this.doorTarget;
        this.fanSpeed = this.fanTarget;
        this.turn = !state.isOffline && (this.isJammed || this.isDoorMoving) ? 1 : 0;
        paintPart(this.doorPart, this.doorRednessTarget);
        paintPart(this.fanPart, this.fanRednessTarget);
        this.hold = 0;
        this.movementSeconds = 0;
        this.needsFrame = true;
    }

    update(state) {
        const previous = this.state;

        if (state.isOffline || previous.isOffline) {
            this.show(state);
            return;
        }

        if (state.doorState !== previous.doorState && state.doorState in EXPECTED_DOOR_SECONDS) {
            this.movementSeconds = 0;
            this.doorBeforeMovement = this.door;
        }

        this.state = state;
        this.needsFrame = true;
    }

    advance(seconds) {
        const wasMoving = this.door !== this.doorTarget || this.fanSpeed !== this.fanTarget || this.isDoorMoving;

        this.movementSeconds += this.isDoorMoving ? seconds : 0;
        this.hold = wasMoving ? HOLD_SECONDS : Math.max(0, this.hold - seconds);

        const isTurned = !this.state.isOffline && (this.isJammed || this.hold > 0);
        this.turn = moveTowards(this.turn, isTurned ? 1 : 0, seconds / TURN_SECONDS);

        paintPart(this.doorPart, moveTowards(this.doorPart.redness, this.doorRednessTarget, seconds / JAM_COLOR_SECONDS));
        paintPart(this.fanPart, moveTowards(this.fanPart.redness, this.fanRednessTarget, seconds / JAM_COLOR_SECONDS));

        const canMove = this.turn === 1 || !isTurned;

        if (canMove && (this.doorTarget >= this.door || this.fanSpeed <= DOOR_WAITS_ABOVE_FAN_SPEED)) {
            this.door = moveTowards(this.door, this.doorTarget, seconds / FAST_DOOR_SECONDS);
        }

        if (canMove && !(this.fanTarget === 1 && this.door < 0.9)) {
            const fanSeconds = this.fanTarget === 1 ? FAN_START_SECONDS : this.state.isFanJammed ? FAN_JAM_SECONDS : FAN_STOP_SECONDS;
            this.fanSpeed = moveTowards(this.fanSpeed, this.fanTarget, seconds / fanSeconds);
        }

        this.fanTurns = (this.fanTurns + this.fanSpeed * FAN_TURNS_PER_SECOND * seconds) % 1;
        this.windTime += this.fanSpeed * seconds / WIND_SECONDS;

        const isDoorStruggling = this.state.isDoorJammed && this.door === this.doorTarget;
        const isAtLimitSwitch = this.state.isLimitSwitchEngaged;

        this.setPose("Turn To Front", this.turn);
        this.setPose("Open Door", this.door);
        this.setPose("Run Fan", this.fanTurns);
        this.setStruggle("Door Jammed Opening", isDoorStruggling && isAtLimitSwitch);
        this.setStruggle("Door Jammed Closing", isDoorStruggling && !isAtLimitSwitch);
        this.setStruggle("Fan Jammed", this.state.isFanJammed && this.state.isFanRunning && this.fanSpeed === 0);
        this.mixer.update(seconds);
        this.fanUnit.rotation.y = this.state.isIntake ? Math.PI : 0;

        this.needsFrame = false;
        this.isAnimated = this.hold > 0 || this.turn !== (isTurned ? 1 : 0) || this.fanSpeed > 0 || wasMoving || this.doorPart.redness > 0 || this.fanPart.redness > 0;
    }

    setPose(name, progress) {
        const action = this.actions[name];
        action.time = Math.min(progress, 0.99999) * action.getClip().duration;
    }

    setStruggle(name, isStruggling) {
        const action = this.actions[name];

        if (isStruggling && !action.enabled) {
            action.reset();
        }

        action.enabled = isStruggling;
    }

    draw() {
        const { renderer, scene, camera, windUniforms } = this.stage;
        const pixelRatio = Math.min(window.devicePixelRatio || 1, MAXIMUM_PIXEL_RATIO);
        const size = Math.round(this.canvas.clientWidth * pixelRatio);

        if (size === 0) {
            this.needsFrame = true;
            return;
        }

        if (this.canvas.height !== size) {
            this.canvas.width = this.canvas.height = size;
        }

        if (renderer.domElement.height < size) {
            renderer.setSize(size, size, false);
        }

        windUniforms.windTime.value = this.windTime;
        windUniforms.windStrength.value = this.fanSpeed;
        windUniforms.windReversal.value = this.state.isIntake ? 1 : 0;
        this.wind.visible = this.fanSpeed > 0;

        this.floorGlow.material.opacity = Math.max(...[this.doorPart, this.fanPart].map((part) => part.glow.floorOpacity * part.redness));
        this.floorGlow.visible = this.floorGlow.material.opacity > 0;

        frameCamera(camera, this.turn);
        scene.add(this.model);
        renderer.setViewport(0, 0, size, size);
        renderer.setScissor(0, 0, size, size);
        renderer.setScissorTest(true);
        renderer.render(scene, camera);
        scene.remove(this.model);

        this.context.clearRect(0, 0, size, size);
        this.context.drawImage(renderer.domElement, 0, renderer.domElement.height - size, size, size, 0, 0, size, size);
        this.canvas.dataset.drawn = "";
    }
}

function requestFrame() {
    if (!isFrameRequested) {
        isFrameRequested = true;
        requestAnimationFrame(renderFrame);
    }
}

function renderFrame(time) {
    isFrameRequested = false;

    const seconds = lastFrameTime === null ? 0 : Math.min((time - lastFrameTime) / 1000, MAXIMUM_FRAME_SECONDS);
    let isAnimated = false;

    for (const view of views.values()) {
        if (view.canvas && !view.canvas.isConnected) {
            view.detach();
        }

        if (!view.canvas || !(view.needsFrame || view.isAnimated)) {
            continue;
        }

        view.advance(seconds);
        view.lastFrameAt = time;

        if (view.isVisible) {
            view.draw();
        }

        isAnimated ||= view.isAnimated || view.needsFrame;
    }

    lastFrameTime = isAnimated ? time : null;

    if (isAnimated) {
        requestFrame();
    }
}

export async function attach(canvas, fanId, modelUrl, state) {
    stagePromise ??= createStage(modelUrl).catch((error) => {
        stagePromise = null;
        throw error;
    });

    const stage = await stagePromise;

    if (!canvas.isConnected) {
        return;
    }

    const view = views.get(fanId) ?? new VentFanView(stage, state);
    views.set(fanId, view);

    if (performance.now() - view.lastFrameAt < CONTINUED_VIEW_MILLISECONDS) {
        view.update(state);
    } else {
        view.show(state);
    }

    view.attach(canvas);
    requestFrame();
}

export function update(fanId, state) {
    views.get(fanId)?.update(state);
    requestFrame();
}

window.addEventListener("resize", () => {
    for (const view of views.values()) {
        view.needsFrame = true;
    }

    requestFrame();
});
