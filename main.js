import * as THREE from 'three';
import { Geolocation } from '@capacitor/geolocation';
import '@fontsource/space-grotesk/400.css';
import '@fontsource/space-grotesk/500.css';
import '@fontsource/space-grotesk/600.css';
import '@fontsource/space-grotesk/700.css';
import '@fontsource/dm-mono/400.css';
import '@fontsource/dm-mono/500.css';
import { Capacitor } from '@capacitor/core';
import { showRadioCloseAd, showRewardedContinue } from './admob.js';
import { createStore } from './store.js';
import './style.css';

const container = document.querySelector('#game');
const scoreNode = document.querySelector('#score');
const gemsNode = document.querySelector('#gems');
const bestNode = document.querySelector('#best');
const levelNode = document.querySelector('#level');
const levelProgressNode = document.querySelector('#level-progress');
const livesNode = document.querySelector('#lives');
const recordNode = document.querySelector('#record');
const overlay = document.querySelector('#overlay');
const playButton = document.querySelector('#play');
const continueButton = document.querySelector('#continue-ad');
const rewardLifeButton = document.querySelector('#reward-life');
const jumpBoostNode = document.querySelector('#jump-boost');
const radioToggle = document.querySelector('#radio-toggle');
const radioPanel = document.querySelector('#radio-panel');
const radioClose = document.querySelector('#radio-close');
const radioStatus = document.querySelector('#radio-status');
const nearbySearch = document.querySelector('#nearby-search');
const citySearch = document.querySelector('#city-search');
const cityName = document.querySelector('#city-name');
const stationList = document.querySelector('#station-list');
const nowPlayingName = document.querySelector('#now-playing-name');
const radioPlayButton = document.querySelector('#radio-play');
const radioAudio = document.querySelector('#radio-audio');
const soundButton = document.querySelector('#sound-toggle');
const settingsToggle = document.querySelector('#settings-toggle');
const settingsPanel = document.querySelector('#settings-panel');
const settingsClose = document.querySelector('#settings-close');
const settingsStatus = document.querySelector('#settings-status');
const tiltSensitivity = document.querySelector('#tilt-sensitivity');
const tiltSensitivityValue = document.querySelector('#tilt-sensitivity-value');
const masterVolume = document.querySelector('#master-volume');
const masterVolumeValue = document.querySelector('#master-volume-value');
const settingsSoundToggle = document.querySelector('#settings-sound-toggle');
const settingsVibrationToggle = document.querySelector('#settings-vibration-toggle');
const pauseButton = document.querySelector('#pause-toggle');
const titleNode = document.querySelector('#title');
const tagNode = document.querySelector('#tag');
const descriptionNode = document.querySelector('#description');
const toast = document.querySelector('#toast');

const scene = new THREE.Scene();
scene.background = new THREE.Color('#090817');
scene.fog = new THREE.FogExp2('#090817', 0.018);

const starPositions = new Float32Array(450 * 3);
for (let i = 0; i < 450; i++) {
  starPositions[i * 3] = (Math.random() - .5) * 100;
  starPositions[i * 3 + 1] = 8 + Math.random() * 38;
  starPositions[i * 3 + 2] = 24 - Math.random() * 160;
}
const starGeometry = new THREE.BufferGeometry();
starGeometry.setAttribute('position', new THREE.BufferAttribute(starPositions, 3));
const stars = new THREE.Points(
  starGeometry,
  new THREE.PointsMaterial({ color: '#b6b5ff', size: .13, sizeAttenuation: true, transparent: true, opacity: .76 }),
);
scene.add(stars);
const moon = new THREE.Mesh(
  new THREE.SphereGeometry(3.2, 24, 16),
  new THREE.MeshStandardMaterial({ color: '#39285d', emissive: '#251544', emissiveIntensity: 1.4, roughness: .8 }),
);
moon.position.set(-25, 22, -86);
scene.add(moon);

const camera = new THREE.PerspectiveCamera(54, innerWidth / innerHeight, 0.1, 180);
camera.position.set(0, 5.3, 10.8);
camera.lookAt(0, 1, -3);

const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: false });
const isLowPowerScreen = () => Math.min(innerWidth, innerHeight) <= 700;
renderer.setPixelRatio(Math.min(devicePixelRatio, isLowPowerScreen() ? 1.35 : 1.7));
renderer.setSize(innerWidth, innerHeight);
renderer.shadowMap.enabled = !isLowPowerScreen();
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.15;
container.prepend(renderer.domElement);

scene.add(new THREE.HemisphereLight('#a9c5ff', '#171025', 1.8));
const keyLight = new THREE.DirectionalLight('#e5f7ff', 2.5);
keyLight.position.set(-4, 10, 5);
keyLight.castShadow = renderer.shadowMap.enabled;
keyLight.shadow.mapSize.set(1024, 1024);
scene.add(keyLight);

const cyanLight = new THREE.PointLight('#85bca9', 18, 22, 2);
cyanLight.position.set(-4, 2.2, -6);
scene.add(cyanLight);
const purpleLight = new THREE.PointLight('#a89bb8', 16, 22, 2);
purpleLight.position.set(4, 2.2, -13);
scene.add(purpleLight);

const mats = {
  road: new THREE.MeshStandardMaterial({ color: '#131329', roughness: .82, metalness: .28 }),
  lane: new THREE.MeshBasicMaterial({ color: '#405070', transparent: true, opacity: .46 }),
  cyan: new THREE.MeshStandardMaterial({ color: '#85bca9', emissive: '#497f70', emissiveIntensity: .62, metalness: .38, roughness: .32 }),
  purple: new THREE.MeshStandardMaterial({ color: '#a89bb8', emissive: '#635a70', emissiveIntensity: .42, metalness: .2, roughness: .38 }),
  dark: new THREE.MeshStandardMaterial({ color: '#17152b', metalness: .58, roughness: .42 }),
  white: new THREE.MeshStandardMaterial({ color: '#f4f4ff', emissive: '#7777aa', emissiveIntensity: .12, roughness: .32 }),
  pink: new THREE.MeshStandardMaterial({ color: '#c9828b', emissive: '#7d4650', emissiveIntensity: .52 }),
  gold: new THREE.MeshStandardMaterial({ color: '#d8bd79', emissive: '#806a38', emissiveIntensity: .62, metalness: .5, roughness: .3 }),
};

const palettes = [
  { accent: '#85bca9', secondary: '#a89bb8', hazard: '#c9828b', reward: '#d8bd79', sky: '#0d1220' },
  { accent: '#8faabd', secondary: '#b294a6', hazard: '#cc8c79', reward: '#ddc493', sky: '#111421' },
  { accent: '#b7a176', secondary: '#83aaa0', hazard: '#c77f86', reward: '#ddc579', sky: '#17131f' },
  { accent: '#8d9fbd', secondary: '#ad93a8', hazard: '#c8877b', reward: '#d8c09a', sky: '#101622' },
  { accent: '#8aafa0', secondary: '#b1a37f', hazard: '#c78193', reward: '#ddc07a', sky: '#14141f' },
];
const theme = {
  accent: new THREE.Color(palettes[0].accent),
  secondary: new THREE.Color(palettes[0].secondary),
  hazard: new THREE.Color(palettes[0].hazard),
  reward: new THREE.Color(palettes[0].reward),
  sky: new THREE.Color(palettes[0].sky),
};
const themeTarget = Object.fromEntries(
  Object.entries(theme).map(([name, color]) => [name, color.clone()]),
);
const starColor = new THREE.Color();
const whiteColor = new THREE.Color('#ffffff');

function setThemeForLevel(currentLevel) {
  const palette = palettes[(currentLevel - 1) % palettes.length];
  for (const [name, hex] of Object.entries(palette)) themeTarget[name].set(hex);
  document.documentElement.style.setProperty('--cyan', palette.accent);
  document.documentElement.style.setProperty('--purple', palette.secondary);
}

function updateTheme(dt) {
  const amount = 1 - Math.exp(-dt * 1.15);
  for (const name of Object.keys(theme)) theme[name].lerp(themeTarget[name], amount);
  mats.cyan.color.copy(theme.accent);
  mats.cyan.emissive.copy(theme.accent).multiplyScalar(.55);
  mats.purple.color.copy(theme.secondary);
  mats.purple.emissive.copy(theme.secondary).multiplyScalar(.4);
  mats.pink.color.copy(theme.hazard);
  mats.pink.emissive.copy(theme.hazard).multiplyScalar(.42);
  mats.gold.color.copy(theme.reward);
  mats.gold.emissive.copy(theme.reward).multiplyScalar(.42);
  scene.background.copy(theme.sky);
  scene.fog.color.copy(theme.sky);
  cyanLight.color.copy(theme.accent);
  purpleLight.color.copy(theme.secondary);
  starColor.copy(theme.accent).lerp(whiteColor, .36);
  stars.material.color.copy(starColor);
  moon.material.color.copy(theme.secondary).multiplyScalar(.42);
  moon.material.emissive.copy(theme.secondary).multiplyScalar(.18);
}

const floor = new THREE.Mesh(new THREE.PlaneGeometry(200, 200), new THREE.MeshStandardMaterial({ color: '#090817', roughness: 1 }));
floor.rotation.x = -Math.PI / 2;
floor.position.y = -0.07;
floor.position.z = -40;
floor.receiveShadow = true;
scene.add(floor);

const road = new THREE.Mesh(new THREE.BoxGeometry(8.7, .12, 150), mats.road);
road.position.set(0, -.02, -50);
road.receiveShadow = true;
scene.add(road);

const laneMarks = [];
for (const x of [-1.45, 1.45]) {
  for (let i = 0; i < 15; i++) {
    const mark = new THREE.Mesh(new THREE.BoxGeometry(.035, .012, 2.5), mats.lane);
    mark.position.set(x, .05, 8 - i * 6);
    scene.add(mark);
    laneMarks.push(mark);
  }
}

const edgeLights = [];
for (const x of [-4.3, 4.3]) {
  for (let i = 0; i < 24; i++) {
    const light = new THREE.Mesh(new THREE.BoxGeometry(.12, .055, 1.25), i % 2 ? mats.cyan : mats.purple);
    light.position.set(x, .04, 8 - i * 4);
    scene.add(light);
    edgeLights.push(light);
  }
}

const gates = [];
for (let i = 0; i < 4; i++) {
  const gate = new THREE.Group();
  const color = i % 2 === 0 ? mats.cyan : mats.purple;
  for (const x of [-4.05, 4.05]) {
    const pillar = new THREE.Mesh(new THREE.BoxGeometry(.12, 3.3, .12), color);
    pillar.position.set(x, 1.65, 0);
    gate.add(pillar);
  }
  const header = new THREE.Mesh(new THREE.BoxGeometry(8.15, .12, .12), color);
  header.position.y = 3.3;
  gate.add(header);
  const inner = new THREE.Mesh(new THREE.BoxGeometry(5.2, .025, .04), mats.white);
  inner.position.set(0, 3.3, .08);
  gate.add(inner);
  gate.position.z = -18 - i * 36;
  scene.add(gate);
  gates.push(gate);
}

const buildings = [];
const buildingMats = [
  new THREE.MeshStandardMaterial({ color: '#111127', metalness: .35, roughness: .68 }),
  new THREE.MeshStandardMaterial({ color: '#19152f', metalness: .4, roughness: .6 }),
  new THREE.MeshStandardMaterial({ color: '#101b2c', metalness: .32, roughness: .63 }),
];
for (let side = -1; side <= 1; side += 2) {
  for (let i = 0; i < 13; i++) {
    const width = 2.4 + Math.random() * 2.7;
    const height = 4 + Math.random() * 12;
    const depth = 2.5 + Math.random() * 5;
    const buildingGroup = new THREE.Group();
    const building = new THREE.Mesh(new THREE.BoxGeometry(width, height, depth), buildingMats[Math.floor(Math.random() * buildingMats.length)]);
    building.position.y = height / 2 - .1;
    building.castShadow = true;
    buildingGroup.add(building);
    buildingGroup.position.set(side * (7.5 + Math.random() * 4), 0, -i * 11 - Math.random() * 5);

    const windowMat = side < 0 ? mats.cyan : mats.purple;
    const rows = Math.floor(height / 1.3);
    const windows = new THREE.InstancedMesh(
      new THREE.BoxGeometry(.15, .32, .03),
      windowMat,
      rows * 2,
    );
    const windowTransform = new THREE.Object3D();
    let windowIndex = 0;
    for (let row = 0; row < rows; row++) {
      for (let col = 0; col < 2; col++) {
        windowTransform.position.set(
          col === 0 ? -width * .22 : width * .22,
          .6 + row * 1.1,
          depth / 2 + .02,
        );
        windowTransform.updateMatrix();
        windows.setMatrixAt(windowIndex++, windowTransform.matrix);
      }
    }
    buildingGroup.add(windows);
    scene.add(buildingGroup);
    buildings.push({ mesh: buildingGroup });
  }
}

function makeRunner() {
  const root = new THREE.Group();
  const suit = new THREE.MeshStandardMaterial({ color: '#eafcff', roughness: .35, metalness: .12 });
  const dark = new THREE.MeshStandardMaterial({ color: '#20203d', roughness: .25, metalness: .3 });
  const visor = new THREE.MeshStandardMaterial({ color: '#62f5e1', emissive: '#23d7c6', emissiveIntensity: 1.3, metalness: .55, roughness: .16 });
  const skin = new THREE.MeshStandardMaterial({ color: '#c99570', roughness: .75 });
  const hairMaterial = new THREE.MeshStandardMaterial({ color: '#342820', roughness: .85 });
  const eyeMaterial = new THREE.MeshStandardMaterial({ color: '#26212a', roughness: .7 });
  const hatMaterial = new THREE.MeshStandardMaterial({ color: '#85bca9', roughness: .48 });
  const shoeMaterial = new THREE.MeshStandardMaterial({ color: '#85bca9', roughness: .4, metalness: .12 });

  const sole = mats.white;
  const flameMat = new THREE.MeshBasicMaterial({ color: '#85bca9', transparent: true, opacity: .85 });

  // Gövde: ceket, bel, omuz, yaka ve parlayan neon dikişler
  const torso = new THREE.Group();
  torso.position.y = 1.02;
  const chest = new THREE.Mesh(new THREE.CapsuleGeometry(.27, .36, 6, 14), suit);
  chest.scale.set(1, 1, .78);
  torso.add(chest);
  const waist = new THREE.Mesh(new THREE.CylinderGeometry(.25, .24, .08, 18), dark);
  waist.scale.z = .8;
  waist.position.y = -.3;
  torso.add(waist);
  const buckle = new THREE.Mesh(new THREE.BoxGeometry(.075, .042, .02), visor);
  buckle.position.set(0, -.3, .205);
  torso.add(buckle);
  const emblem = new THREE.Mesh(new THREE.TorusGeometry(.06, .013, 8, 24), visor);
  emblem.position.set(0, .09, .207);
  torso.add(emblem);
  const emblemCore = new THREE.Mesh(new THREE.SphereGeometry(.026, 10, 8), visor);
  emblemCore.position.set(0, .09, .207);
  torso.add(emblemCore);
  for (const side of [-1, 1]) {
    const seam = new THREE.Mesh(new THREE.BoxGeometry(.024, .5, .02), visor);
    seam.position.set(side * .12, .02, .2);
    torso.add(seam);
    const shoulder = new THREE.Mesh(new THREE.SphereGeometry(.125, 14, 10), dark);
    shoulder.position.set(side * .29, .3, 0);
    torso.add(shoulder);
  }
  const collar = new THREE.Mesh(new THREE.TorusGeometry(.16, .05, 8, 20), dark);
  collar.rotation.x = Math.PI / 2;
  collar.position.y = .42;
  torso.add(collar);
  root.add(torso);

  const neck = new THREE.Mesh(new THREE.CylinderGeometry(.07, .08, .16, 10), skin);
  neck.position.set(0, 1.5, 0);
  root.add(neck);

  // Kafa: yüz, burun, göz, ağız, neon gözlük ve kulaklık
  const head = new THREE.Mesh(new THREE.SphereGeometry(.26, 26, 18), skin);
  head.scale.set(1, 1.13, .92);
  head.position.set(0, 1.68, -.04);
  root.add(head);
  const nose = new THREE.Mesh(new THREE.SphereGeometry(.028, 8, 6), skin);
  nose.position.set(0, 1.65, .214);
  root.add(nose);
  for (const side of [-1, 1]) {
    const eye = new THREE.Mesh(new THREE.SphereGeometry(.022, 8, 6), eyeMaterial);
    eye.position.set(side * .075, 1.705, .2);
    root.add(eye);
    const lens = new THREE.Mesh(new THREE.TorusGeometry(.066, .011, 8, 22), visor);
    lens.position.set(side * .075, 1.705, .207);
    root.add(lens);
    const cup = new THREE.Mesh(new THREE.CylinderGeometry(.1, .1, .065, 18), dark);
    cup.rotation.z = Math.PI / 2;
    cup.position.set(side * .262, 1.68, -.03);
    root.add(cup);
    const cupRing = new THREE.Mesh(new THREE.TorusGeometry(.082, .013, 8, 20), visor);
    cupRing.rotation.y = Math.PI / 2;
    cupRing.position.set(side * .298, 1.68, -.03);
    root.add(cupRing);
  }
  const bridge = new THREE.Mesh(new THREE.BoxGeometry(.04, .012, .012), visor);
  bridge.position.set(0, 1.715, .208);
  root.add(bridge);
  const mouth = new THREE.Mesh(new THREE.BoxGeometry(.07, .016, .012), eyeMaterial);
  mouth.position.set(0, 1.6, .196);
  root.add(mouth);

  // Sırt çantası / jet: arkada, alev animasyonlu
  const pack = new THREE.Mesh(new THREE.BoxGeometry(.4, .5, .16), dark);
  pack.position.set(0, 1.05, -.28);
  root.add(pack);
  const flames = [];
  for (const side of [-1, 1]) {
    const trim = new THREE.Mesh(new THREE.BoxGeometry(.035, .42, .02), visor);
    trim.position.set(side * .12, 1.05, -.365);
    root.add(trim);
    const thruster = new THREE.Mesh(new THREE.CylinderGeometry(.05, .06, .13, 10), dark);
    thruster.position.set(side * .11, .74, -.28);
    root.add(thruster);
    const flameGeometry = new THREE.ConeGeometry(.045, .24, 8);
    flameGeometry.rotateX(Math.PI);
    flameGeometry.translate(0, -.12, 0);
    const flame = new THREE.Mesh(flameGeometry, flameMat);
    flame.position.set(side * .11, .675, -.28);
    root.add(flame);
    flames.push(flame);
  }

  // Kollar (omuzdan dönen pivot), bacaklar (kalça + diz pivotu), spor ayakkabı
  const arms = [], legs = [], shins = [];
  for (const side of [-1, 1]) {
    const armPivot = new THREE.Group();
    armPivot.position.set(side * .38, 1.3, 0);
    armPivot.rotation.z = side * -.12;
    const sleeve = new THREE.Mesh(new THREE.CapsuleGeometry(.085, .3, 4, 10), suit);
    sleeve.position.y = -.21;
    armPivot.add(sleeve);
    const band = new THREE.Mesh(new THREE.TorusGeometry(.088, .013, 8, 18), visor);
    band.rotation.x = Math.PI / 2;
    band.position.y = -.4;
    armPivot.add(band);
    const glove = new THREE.Mesh(new THREE.SphereGeometry(.088, 12, 10), dark);
    glove.position.y = -.5;
    armPivot.add(glove);
    root.add(armPivot);
    arms.push(armPivot);

    const legPivot = new THREE.Group();
    legPivot.position.set(side * .16, .69, 0);
    const thigh = new THREE.Mesh(new THREE.CapsuleGeometry(.105, .14, 4, 10), dark);
    thigh.position.y = -.17;
    legPivot.add(thigh);
    const stripe = new THREE.Mesh(new THREE.BoxGeometry(.018, .3, .05), visor);
    stripe.position.set(side * .1, -.17, 0);
    legPivot.add(stripe);
    const shinPivot = new THREE.Group();
    shinPivot.position.y = -.33;
    const shin = new THREE.Mesh(new THREE.CapsuleGeometry(.08, .08, 4, 10), dark);
    shin.position.y = -.13;
    shinPivot.add(shin);
    const sneaker = new THREE.Group();
    sneaker.position.y = -.22;
    const sneakerSole = new THREE.Mesh(new THREE.BoxGeometry(.23, .06, .4), sole);
    sneakerSole.position.set(0, -.03, .06);
    const sneakerUpper = new THREE.Mesh(new THREE.BoxGeometry(.2, .09, .3), shoeMaterial);
    sneakerUpper.position.set(0, .03, .03);
    const sneakerToe = new THREE.Mesh(new THREE.SphereGeometry(.1, 12, 8), shoeMaterial);
    sneakerToe.scale.set(1, .62, 1.1);
    sneakerToe.position.set(0, .015, .16);
    const sneakerGlow = new THREE.Mesh(new THREE.BoxGeometry(.235, .014, .405), visor);
    sneakerGlow.position.set(0, -.058, .06);
    sneaker.add(sneakerSole, sneakerUpper, sneakerToe, sneakerGlow);
    shinPivot.add(sneaker);
    legPivot.add(shinPivot);
    root.add(legPivot);
    legs.push(legPivot);
    shins.push(shinPivot);
  }

  const cap = new THREE.Group();
  const capCrown = new THREE.Mesh(new THREE.CylinderGeometry(.17, .27, .17, 12), hatMaterial);
  capCrown.position.y = 2.01;
  const capBrim = new THREE.Mesh(new THREE.BoxGeometry(.32, .045, .25), hatMaterial);
  capBrim.position.set(0, 1.96, .18);
  cap.add(capCrown, capBrim);
  root.add(cap);
  const beanie = new THREE.Group();
  const beanieBody = new THREE.Mesh(new THREE.CylinderGeometry(.22, .25, .22, 12), hatMaterial);
  beanieBody.position.y = 1.98;
  const beanieTop = new THREE.Mesh(new THREE.SphereGeometry(.22, 12, 8), hatMaterial);
  beanieTop.scale.y = .45;
  beanieTop.position.y = 2.08;
  beanie.add(beanieBody, beanieTop);
  root.add(beanie);

  const hairStyles = [];
  const shortHair = new THREE.Group();
  const shortCap = new THREE.Mesh(new THREE.SphereGeometry(.23, 12, 8), hairMaterial);
  shortCap.scale.y = .48;
  shortCap.position.y = 1.86;
  shortHair.add(shortCap);
  root.add(shortHair);
  hairStyles.push(shortHair);
  const longHair = new THREE.Group();
  longHair.add(shortCap.clone());
  for (const side of [-1, 1]) {
    const lock = new THREE.Mesh(new THREE.CapsuleGeometry(.045, .28, 3, 6), hairMaterial);
    lock.position.set(side * .2, 1.64, -.015);
    longHair.add(lock);
  }
  root.add(longHair);
  hairStyles.push(longHair);
  const curlyHair = new THREE.Group();
  for (let i = 0; i < 7; i++) {
    const curl = new THREE.Mesh(new THREE.SphereGeometry(.09, 8, 6), hairMaterial);
    const angle = (i / 7) * Math.PI * 2;
    curl.position.set(Math.sin(angle) * .17, 1.83 + Math.cos(angle) * .04, Math.cos(angle) * .14);
    curlyHair.add(curl);
  }
  root.add(curlyHair);
  hairStyles.push(curlyHair);

  const board = new THREE.Group();
  const deckMaterial = new THREE.MeshStandardMaterial({ color: '#a89bb8', emissive: '#55475f', emissiveIntensity: .35, metalness: .45, roughness: .32 });
  const deck = new THREE.Mesh(new THREE.BoxGeometry(.66, .1, 1.18), deckMaterial);
  deck.position.y = .07;
  board.add(deck);
  const wheelMaterial = new THREE.MeshStandardMaterial({ color: '#d8bd79', roughness: .42 });
  for (const x of [-.29, .29]) {
    for (const z of [-.36, .36]) {
      const wheel = new THREE.Mesh(new THREE.CylinderGeometry(.075, .075, .09, 10), wheelMaterial);
      wheel.rotation.z = Math.PI / 2;
      wheel.position.set(x, .02, z);
      board.add(wheel);
    }
  }
  root.add(board);
  cap.visible = false;
  beanie.visible = false;
  for (const style of hairStyles) style.visible = false;
  board.visible = false;

  const glow = new THREE.PointLight('#55ffe7', 1.8, 3, 2);
  glow.position.set(0, 1.1, -.4);
  root.add(glow);

  root.position.set(0, 0, 3);
  scene.add(root);
  return { root, arms, legs, shins, flames, flameMat, suit, dark, visor, skin, hairMaterial, hatMaterial, shoeMaterial, deckMaterial, cap, beanie, board, hairStyles, torso };
}
const runner = makeRunner();

const characterStyles = {
  character_nova: { suit: '#dce8e3', dark: '#293a38', visor: '#85bca9' },
  character_sage: { suit: '#cdd9c8', dark: '#354238', visor: '#96b39a' },
  character_dusk: { suit: '#dfd0c8', dark: '#48373c', visor: '#c49588' },
};
const jacketColors = { jacket_tide: '#829e9d', jacket_clay: '#b48f84', daily_jacket: '#a99aaf' };
const shoeColors = { shoes_mint: '#91b9a2', shoes_amber: '#c7a969', daily_shoes: '#c4aa78' };
const hatColors = { hat_cap: '#819d95', hat_beanie: '#a98983', daily_cap: '#91b5a8' };
const faceTones = { light: '#e8c9aa', medium: '#c99570', warm: '#a96f51', deep: '#704735' };

function applyRunnerAppearance(appearance) {
  const style = characterStyles[appearance.character] || characterStyles.character_nova;
  const suitColor = jacketColors[appearance.jacket] || style.suit;
  const shoesColor = shoeColors[appearance.shoes] || style.visor;
  const hatColor = hatColors[appearance.hat] || appearance.dailyOutfit?.color || style.visor;
  runner.suit.color.set(suitColor);
  runner.dark.color.set(style.dark);
  runner.visor.color.set(style.visor);
  runner.visor.emissive.copy(runner.visor.color).multiplyScalar(.35);
  runner.flameMat.color.set(style.visor);
  runner.skin.color.set(faceTones[appearance.face] || faceTones.medium);
  runner.hairMaterial.color.set(appearance.gender === 'male' ? '#29252b' : '#342820');
  runner.shoeMaterial.color.set(shoesColor);
  runner.hatMaterial.color.set(hatColor);
  runner.cap.visible = appearance.hat === 'hat_cap' || appearance.hat === 'daily_cap';
  runner.beanie.visible = appearance.hat === 'hat_beanie';
  runner.board.visible = appearance.board === 'board_moon';
  for (let i = 0; i < runner.hairStyles.length; i++) {
    runner.hairStyles[i].visible = ['short', 'long', 'curly'][i] === appearance.hair;
  }
  const feminine = appearance.gender !== 'male';
  runner.torso.scale.x = feminine ? .91 : 1.08;
  runner.arms[0].position.x = feminine ? -.35 : -.4;
  runner.arms[1].position.x = feminine ? .35 : .4;
}

const store = createStore({
  onAppearanceChange: applyRunnerAppearance,
  onWalletChange: () => {},
});

const objects = [];
const laneX = [-2.9, 0, 2.9];
let status = 'menu';
let lane = 1;
let targetX = 0;
let jumpVelocity = 0;
let jumpBoosts = 0;
let score = 0;
let gems = 0;
let lives = 3;
let elapsed = 0;
let level = 1;
let spawnIn = 1.5;
let speed = 16;
let shake = 0;
let toastTimer;
let invulnerable = 0;
let overAt = 0;
let continueUsed = false;
let audioContext;
let soundEnabled = localStorage.getItem('neon-sprint-3d-sound') !== 'off';
let vibrationEnabled = localStorage.getItem('neon-sprint-3d-vibration') !== 'off';
const savedVolume = Number(localStorage.getItem('neon-sprint-3d-volume') || 70);
let masterVolumeLevel = Number.isInteger(savedVolume) && savedVolume >= 0 && savedVolume <= 100 ? savedVolume : 70;
let best = Number(localStorage.getItem('neon-sprint-3d-best') || 0);
bestNode.textContent = String(best).padStart(5, '0');
recordNode.textContent = String(best).padStart(5, '0');
soundButton.textContent = soundEnabled ? '♫' : '♪';
soundButton.setAttribute('aria-label', soundEnabled ? 'Sesi kapat' : 'Sesi aç');
masterVolume.value = String(masterVolumeLevel);
masterVolumeValue.textContent = `%${masterVolumeLevel}`;
radioAudio.volume = masterVolumeLevel / 100;

function updateAudioSettingsUi() {
  settingsSoundToggle.textContent = `OYUN SESİ: ${soundEnabled ? 'AÇIK' : 'KAPALI'}`;
  settingsSoundToggle.setAttribute('aria-pressed', String(soundEnabled));
  settingsSoundToggle.classList.toggle('selected', soundEnabled);
  settingsVibrationToggle.textContent = `TİTREŞİM: ${vibrationEnabled ? 'AÇIK' : 'KAPALI'}`;
  settingsVibrationToggle.setAttribute('aria-pressed', String(vibrationEnabled));
  settingsVibrationToggle.classList.toggle('selected', vibrationEnabled);
}

function vibrate(pattern) {
  if (!vibrationEnabled || !navigator.vibrate) return;
  navigator.vibrate(pattern);
}

updateAudioSettingsUi();

function setSoundEnabled(enabled) {
  soundEnabled = enabled;
  localStorage.setItem('neon-sprint-3d-sound', enabled ? 'on' : 'off');
  soundButton.textContent = enabled ? '♫' : '♪';
  soundButton.setAttribute('aria-label', enabled ? 'Sesi kapat' : 'Sesi aç');
  updateAudioSettingsUi();
  if (enabled) playSound('gem');
}

masterVolume.addEventListener('input', () => {
  masterVolumeLevel = Number(masterVolume.value);
  masterVolumeValue.textContent = `%${masterVolumeLevel}`;
  localStorage.setItem('neon-sprint-3d-volume', String(masterVolumeLevel));
  radioAudio.volume = masterVolumeLevel / 100;
});
settingsSoundToggle.addEventListener('click', () => setSoundEnabled(!soundEnabled));
settingsVibrationToggle.addEventListener('click', () => {
  vibrationEnabled = !vibrationEnabled;
  localStorage.setItem('neon-sprint-3d-vibration', vibrationEnabled ? 'on' : 'off');
  updateAudioSettingsUi();
  if (vibrationEnabled) vibrate(35);
});

function playSound(kind) {
  if (!soundEnabled) return;
  const AudioContextClass = window.AudioContext || window.webkitAudioContext;
  if (!AudioContextClass) return;
  audioContext ??= new AudioContextClass();
  if (audioContext.state === 'suspended') audioContext.resume();

  const now = audioContext.currentTime;
  const notes = {
    jump: [440, 660],
    gem: [740, 990, 1320],
    hit: [190, 110],
    over: [330, 247, 165],
  }[kind];
  if (!notes) return;
  notes.forEach((frequency, index) => {
    const oscillator = audioContext.createOscillator();
    const gain = audioContext.createGain();
    const start = now + index * (kind === 'gem' ? .055 : .075);
    oscillator.type = kind === 'hit' || kind === 'over' ? 'triangle' : 'sine';
    oscillator.frequency.setValueAtTime(frequency, start);
    oscillator.frequency.exponentialRampToValueAtTime(frequency * (kind === 'hit' ? .62 : 1.18), start + .12);
    gain.gain.setValueAtTime(.0001, start);
    gain.gain.exponentialRampToValueAtTime(
      Math.max(.0001, (kind === 'gem' ? .11 : .075) * (masterVolumeLevel / 100)),
      start + .012,
    );
    gain.gain.exponentialRampToValueAtTime(.0001, start + .19);
    oscillator.connect(gain);
    gain.connect(audioContext.destination);
    oscillator.start(start);
    oscillator.stop(start + .2);
  });
}

const geometry = {
  block: new THREE.BoxGeometry(1.05, 1.35, .9),
  barrier: new THREE.BoxGeometry(1.35, .55, .7),
  gem: new THREE.OctahedronGeometry(.34, 0),
};

function addObstacle(x, z, kind) {
  const root = new THREE.Group();
  if (kind === 'block') {
    const core = new THREE.Mesh(geometry.block, mats.pink);
    core.position.y = .68;
    core.castShadow = true;
    root.add(core);
    const stripe = new THREE.Mesh(new THREE.BoxGeometry(1.1, .12, .93), mats.white);
    stripe.position.y = .72;
    root.add(stripe);
  } else {
    const base = new THREE.Mesh(geometry.barrier, mats.pink);
    base.position.y = .55;
    base.castShadow = true;
    root.add(base);
    const glowBar = new THREE.Mesh(new THREE.BoxGeometry(1.37, .1, .73), mats.white);
    glowBar.position.y = .57;
    root.add(glowBar);
    for (const dx of [-.48, .48]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(.12, .55, .12), mats.dark);
      post.position.set(dx, .27, 0);
      root.add(post);
    }
  }
  root.position.set(x, 0, z);
  scene.add(root);
  objects.push({ mesh: root, kind, isGem: false, hit: false });
}

function addGem(x, z, height = 1.15) {
  const gem = new THREE.Mesh(geometry.gem, mats.gold);
  gem.position.set(x, height, z);
  gem.castShadow = true;
  scene.add(gem);
  objects.push({ mesh: gem, kind: 'gem', isGem: true, height, hit: false });
}

function addJumpBoot(x, z) {
  const boot = new THREE.Group();
  const material = new THREE.MeshStandardMaterial({ color: '#91b9a2', emissive: '#3e806d', emissiveIntensity: .65, metalness: .2, roughness: .34 });
  const sole = new THREE.Mesh(new THREE.BoxGeometry(.43, .08, .5), mats.gold);
  sole.position.y = -.13;
  const shoe = new THREE.Mesh(new THREE.BoxGeometry(.36, .18, .42), material);
  shoe.position.set(0, -.02, .035);
  const ankle = new THREE.Mesh(new THREE.BoxGeometry(.2, .2, .18), material);
  ankle.position.set(0, .13, -.11);
  boot.add(sole, shoe, ankle);
  boot.position.set(x, 1.08, z);
  scene.add(boot);
  objects.push({ mesh: boot, kind: 'jump-boot', isJumpBoost: true, hit: false });
}

function spawnPattern() {
  const rowZ = -62;
  const patternIndex = Math.floor(elapsed / 1.75);
  const blockedLane = patternIndex === 0 ? 0 : patternIndex === 1 ? 2 : Math.floor(Math.random() * 3);
  const kind = patternIndex === 0 ? 'block' : patternIndex === 1 ? 'barrier' : Math.random() > .5 ? 'block' : 'barrier';
  addObstacle(laneX[blockedLane], rowZ, kind);
  if (Math.random() > .22) {
    const gemLane = (blockedLane + 1 + Math.floor(Math.random() * 2)) % 3;
    addGem(laneX[gemLane], rowZ - 1);
    if (Math.random() > .48) addGem(laneX[gemLane], rowZ - 4.2);
    if (Math.random() > .65) addGem(laneX[gemLane], rowZ - 7.4);
    if (patternIndex === 2 || Math.random() > .8) addJumpBoot(laneX[gemLane], rowZ - 5.8);
  }
}

function announce(text) {
  toast.textContent = text;
  toast.classList.add('show');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => toast.classList.remove('show'), 1000);
}

const radioApiHosts = [
  'https://de1.api.radio-browser.info',
  'https://nl1.api.radio-browser.info',
  'https://at1.api.radio-browser.info',
];
let currentStation = null;
let radioStartedAt = 0;
let lastRadioCloseAd = 0;
let radioSearchBusy = false;
const LAST_STATION_KEY='last_radio_station';
let autoPlayEnabled = true;
function radioMessage(text, status = 'Bir istasyon seç') {
  radioStatus.textContent = status;
  stationList.replaceChildren();
  const empty = document.createElement('div');
  empty.className = 'station-empty';
  empty.textContent = text;
  stationList.append(empty);
}

async function fetchRadioStations(path) {
  let lastError;
  for (const host of radioApiHosts) {
    try {
      const response = await fetch(`${host}${path}`, { signal: AbortSignal.timeout(9000) });
      if (!response.ok) throw new Error(`Radyo listesi yanıt vermedi (${response.status}).`);
      const stations = await response.json();
      if (!Array.isArray(stations)) throw new Error('Radyo listesi okunamadı.');
    const musicTags = /pop|rock|arabesk|türkü|müzik|music/i;
const usable = stations.filter(station => {
  const tags = (station.tags || '').toLowerCase();
  return musicTags.test(tags);
});

if (usable.length > 0 && autoPlayEnabled && !currentStation) {
  playStation(usable[0]);
}

    } catch (error) {
      lastError = error;
    }
  }
  if (lastError) throw lastError;
  return [];
}

function renderStations(stations) {
  stationList.replaceChildren();
  if (stations.length === 0) {
    radioMessage('Bu aramada güvenli internet yayını bulunamadı. Başka bir şehir deneyebilirsin.', 'Sonuç bulunamadı');
    return;
  }
  radioStatus.textContent = `${stations.length} istasyon bulundu`;
  for (const station of stations.slice(0, 25)) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'station-choice';
    button.dataset.stationId = station.stationuuid;
    button.setAttribute('aria-current', String(currentStation?.stationuuid === station.stationuuid));
    const name = document.createElement('span');
    name.textContent = station.name;
    const details = document.createElement('small');
    details.textContent = [station.country, station.language, station.codec].filter(Boolean).join(' · ');
    button.append(name, details);
    button.addEventListener('click', () => playStation(station));
    stationList.append(button);
  }
}

async function findNearbyStations() {
  if (radioSearchBusy) return;
  radioSearchBusy = true;
  nearbySearch.disabled = true;
  radioMessage('Konum izni bekleniyor…', 'Yakın istasyonlar aranıyor');
  try {
    let position;
    if (Capacitor.isNativePlatform()) {
      const permission = await Geolocation.requestPermissions({ permissions: ['coarseLocation'] });
      if (permission.coarseLocation !== 'granted') throw new Error('Konum izni verilmedi. Şehir adıyla arayabilirsin.');
      position = await Geolocation.getCurrentPosition({ enableHighAccuracy: false, timeout: 12000, maximumAge: 300000 });
    } else {
      if (!navigator.geolocation) throw new Error('Bu tarayıcı konum aramasını desteklemiyor. Şehir adıyla arayabilirsin.');
      position = await new Promise((resolve, reject) => {
        navigator.geolocation.getCurrentPosition(resolve, reject, { enableHighAccuracy: false, timeout: 12000, maximumAge: 300000 });
      });
    }
    const latitude = position.coords.latitude.toFixed(1);
    const longitude = position.coords.longitude.toFixed(1);
    const params = new URLSearchParams({
      geo_lat: latitude,
      geo_long: longitude,
      geo_distance: '50000',
      is_https: 'true',
      hidebroken: 'true',
      limit: '25',
      order: 'clickcount',
      reverse: 'true',
    });
    renderStations(await fetchRadioStations(`/json/stations/search?${params}`));
  } catch (error) {
    radioMessage(error.message || 'Konumla arama başarısız oldu. Şehir adıyla deneyebilirsin.', 'Konum araması yapılamadı');
  } finally {
    radioSearchBusy = false;
    nearbySearch.disabled = false;
  }
}

async function findCityStations(city) {
  const cleanCity = city.trim();
  if (!cleanCity || radioSearchBusy) return;
  radioSearchBusy = true;
  nearbySearch.disabled = true;
  radioMessage(`${cleanCity} için istasyonlar aranıyor…`, 'Şehir aranıyor');
  try {
    const path = `/json/stations/bycity/${encodeURIComponent(cleanCity)}?hidebroken=true&is_https=true&limit=25&order=clickcount&reverse=true`;
    renderStations(await fetchRadioStations(path));
  } catch (error) {
    radioMessage(error.message || 'Radyo listesi alınamadı. İnternet bağlantını kontrol et.', 'Arama başarısız');
  } finally {
    radioSearchBusy = false;
    nearbySearch.disabled = false;
  }
}

async function playStation(station) {
  currentStation = station;
  nowPlayingName.textContent = station.name;
  radioPlayButton.disabled = false;
  radioPlayButton.textContent = 'Ⅱ';
  radioPlayButton.setAttribute('aria-label', 'Radyoyu durdur');
  radioMessage('Yayın başlatılıyor…', 'Bağlanıyor');
  radioAudio.pause();
  radioAudio.src = station.url_resolved;
  radioAudio.load();
  try {
    await radioAudio.play();
    radioStartedAt = Date.now();
    radioStatus.textContent = 'Canlı yayın';
    document.querySelector('.station-live').classList.add('playing');
    stationList.querySelectorAll('.station-choice').forEach(button => {
      button.setAttribute('aria-current', String(button.dataset.stationId === station.stationuuid));
    });
    if ('mediaSession' in navigator && 'MediaMetadata' in window) {
      navigator.mediaSession.metadata = new MediaMetadata({
        title: station.name,
        artist: station.country || 'İnternet radyosu',
        album: 'Neon Sprint 3D',
      });
    }
  } catch {
    radioStatus.textContent = 'Yayın açılamadı';
    announce('Bu istasyon açılamadı. Başka bir istasyon dene.');
  }
}

async function stopRadio() {
  const wasPlaying = !radioAudio.paused;
  radioAudio.pause();
  radioAudio.removeAttribute('src');
  radioAudio.load();
  document.querySelector('.station-live').classList.remove('playing');
  radioPlayButton.textContent = '▶';
  radioPlayButton.setAttribute('aria-label', 'Radyoyu başlat');
  if (!wasPlaying) return;
  radioStatus.textContent = 'Yayın durduruldu';

  const listenedFor = Date.now() - radioStartedAt;
  const cooldownPassed = Date.now() - lastRadioCloseAd > 180000;
  if (listenedFor < 20000 || !cooldownPassed) return;
  lastRadioCloseAd = Date.now();
  try {
    await showRadioCloseAd();
  } catch (error) {
    announce(error.message || 'Radyo durdu; reklam şu anda gösterilemiyor.');
  }
}

function closeRadioPanel() {
  radioPanel.hidden = true;
  radioToggle.setAttribute('aria-expanded', 'false');
  stopRadio();
}

const controlModeKey = 'neon-sprint-3d-control-mode';
const controlSensitivityKey = 'neon-sprint-3d-tilt-sensitivity';
const savedControlMode = localStorage.getItem(controlModeKey);
let controlMode = ['touch', 'tilt', 'both'].includes(savedControlMode) ? savedControlMode : 'touch';
const savedSensitivity = Number(localStorage.getItem(controlSensitivityKey) || 16);
tiltSensitivity.value = String(Number.isInteger(savedSensitivity) && savedSensitivity >= 10 && savedSensitivity <= 30 ? savedSensitivity : 16);
tiltSensitivityValue.textContent = `${tiltSensitivity.value}°`;
let tiltArmed = true;
let lastTiltMove = 0;

function updateControlSettings() {
  for (const button of document.querySelectorAll('#control-modes button')) {
    const selected = button.dataset.mode === controlMode;
    button.classList.toggle('selected', selected);
    button.setAttribute('aria-pressed', String(selected));
  }
}

function handleDeviceOrientation(event) {
  if (controlMode === 'touch') return;
  const angle = screen.orientation?.angle ?? window.orientation ?? 0;
  const tilt = angle === 90 ? event.beta : angle === 270 || angle === -90 ? -event.beta : event.gamma;
  if (typeof tilt !== 'number' || !Number.isFinite(tilt)) return;
  const threshold = Number(tiltSensitivity.value);
  if (Math.abs(tilt) < threshold * .4) {
    tiltArmed = true;
    return;
  }
  if (Math.abs(tilt) < threshold || !tiltArmed || Date.now() - lastTiltMove < 280) return;
  tiltArmed = false;
  lastTiltMove = Date.now();
  moveLane(tilt > 0 ? 1 : -1);
}

async function setControlMode(mode, requestPermission = true) {
  if (!['touch', 'tilt', 'both'].includes(mode)) return;
  if (mode !== 'touch') {
    if (!window.DeviceOrientationEvent) {
      settingsStatus.textContent = 'Bu cihazda eğim sensörü kullanılamıyor; dokunmatik modu seçebilirsin.';
      return;
    }
    if (requestPermission && typeof window.DeviceOrientationEvent.requestPermission === 'function') {
      try {
        const permission = await window.DeviceOrientationEvent.requestPermission();
        if (permission !== 'granted') {
          settingsStatus.textContent = 'Eğim sensörü izni verilmedi. Dokunmatik kontrol kullanılmaya devam eder.';
          return;
        }
      } catch (error) {
        settingsStatus.textContent = error instanceof Error ? error.message : 'Eğim sensörüne erişilemedi.';
        return;
      }
    }
    window.addEventListener('deviceorientation', handleDeviceOrientation, true);
    settingsStatus.textContent = 'Eğim kontrolü açık. Telefonu sağa veya sola yatır.';
  } else {
    window.removeEventListener('deviceorientation', handleDeviceOrientation, true);
    settingsStatus.textContent = 'Dokunmatik yön kontrolü açık.';
  }
  controlMode = mode;
  localStorage.setItem(controlModeKey, mode);
  tiltArmed = true;
  updateControlSettings();
}

updateControlSettings();
setControlMode(controlMode, false);
document.querySelector('#control-modes').addEventListener('click', event => {
  const button = event.target.closest('button[data-mode]');
  if (button) setControlMode(button.dataset.mode);
});
tiltSensitivity.addEventListener('input', () => {
  tiltSensitivityValue.textContent = `${tiltSensitivity.value}°`;
  localStorage.setItem(controlSensitivityKey, tiltSensitivity.value);
});
settingsToggle.addEventListener('click', () => {
  const open = settingsPanel.hidden;
  document.querySelector('#radio-panel').hidden = true;
  document.querySelector('#radio-toggle').setAttribute('aria-expanded', 'false');
  document.querySelector('#store-panel').hidden = true;
  document.querySelector('#store-toggle').setAttribute('aria-expanded', 'false');
  settingsPanel.hidden = !open;
  settingsToggle.setAttribute('aria-expanded', String(open));
});
settingsClose.addEventListener('click', () => {
  settingsPanel.hidden = true;
  settingsToggle.setAttribute('aria-expanded', 'false');
});

radioToggle.addEventListener('click', () => {
  settingsPanel.hidden = true;
  settingsToggle.setAttribute('aria-expanded', 'false');
  document.querySelector('#store-panel').hidden = true;
  document.querySelector('#store-toggle').setAttribute('aria-expanded', 'false');
  if (!radioPanel.hidden) {
    closeRadioPanel();
    return;
  }
  radioPanel.hidden = false;
  radioToggle.setAttribute('aria-expanded', 'true');
});
radioClose.addEventListener('click', closeRadioPanel);
nearbySearch.addEventListener('click', findNearbyStations);
citySearch.addEventListener('submit', event => {
  event.preventDefault();
  findCityStations(cityName.value);
});
radioPlayButton.addEventListener('click', async () => {
  if (!currentStation) return;
  if (!radioAudio.paused) {
    await stopRadio();
  } else {
    await playStation(currentStation);
  }
});
radioAudio.addEventListener('error', () => {
  radioStatus.textContent = 'Yayın bağlantısı kesildi';
  document.querySelector('.station-live').classList.remove('playing');
});

function resetGame() {
  for (const item of objects) scene.remove(item.mesh);
  objects.length = 0;
  status = 'running';
  lane = 1;
  targetX = 0;
  runner.root.position.set(0, 0, 3);
  runner.root.rotation.set(0, 0, 0);
  jumpVelocity = 0;
  score = 0;
  gems = 0;
  jumpBoosts = 0;
  jumpBoostNode.hidden = true;
  lives = 3;
  continueUsed = false;
  level = 1;
  levelNode.textContent = '01';
  levelProgressNode.style.width = '0%';
  setThemeForLevel(1);
  elapsed = 0;
  speed = 16;
  spawnIn = 1.1;
  shake = 0;
  scoreNode.textContent = '00000';
  gemsNode.textContent = `◇ ${store.getWallet()}`;
  livesNode.textContent = '♥ ♥ ♥';
  invulnerable = 0;
  runner.root.visible = true;
  pauseButton.textContent = 'Ⅱ';
  pauseButton.setAttribute('aria-label', 'Oyunu duraklat');
  overlay.classList.add('hidden');
  continueButton.hidden = true;
  rewardLifeButton.hidden = true;
}

function takeHit() {
  if (invulnerable > 0) return;
  lives--;
  livesNode.textContent = `${'♥ '.repeat(lives)}${'♡ '.repeat(3 - lives)}`.trim();
  invulnerable = 1.25;
  shake = .12;
  score = Math.max(0, score - 100);
  playSound('hit');
  announce(lives > 0 ? 'DİKKAT! 1 ENERJİ AZALDI' : 'ENERJİ TÜKENDİ');
  if (lives === 0) {
    finishGame();
  }
}

function finishGame() {
  status = 'over';
  overAt = performance.now();
  runner.root.visible = true;
  shake = .22;
  vibrate([90, 35, 90]);
  playSound('over');
  best = Math.max(best, Math.floor(score));
  localStorage.setItem('neon-sprint-3d-best', best);
  bestNode.textContent = String(best).padStart(5, '0');
  recordNode.textContent = String(best).padStart(5, '0');
  tagNode.textContent = 'KOŞU TAMAMLANDI';
  titleNode.innerHTML = `SKOR<br><span>${String(Math.floor(score)).padStart(5, '0')}</span>`;
  descriptionNode.textContent = `Topladığın kristal: ${gems}. Bir tur daha koşup rekorunu geç!`;
  playButton.innerHTML = 'TEKRAR DENE <span>↗</span>';
  continueButton.hidden = !Capacitor.isNativePlatform() || continueUsed;
  rewardLifeButton.hidden = true;
  setTimeout(() => overlay.classList.remove('hidden'), 250);
}

function moveLane(direction) {
  if (status !== 'running') return;
  lane = THREE.MathUtils.clamp(lane + direction, 0, 2);
  targetX = laneX[lane];
}

function jump() {
  if (status !== 'running' || runner.root.position.y > .025) return;
  if (jumpBoosts > 0) {
    jumpBoosts--;
    jumpVelocity = 16.5;
    for (let i = 0; i < 2; i++) {
      const z = -12 - i * 4;
      const flightTime = (3 - z) / speed;
      const height = Math.max(0, jumpVelocity * flightTime - 12.5 * flightTime ** 2) + 1.05;
      addGem(laneX[lane], z, height);
    }
    jumpBoostNode.hidden = jumpBoosts === 0;
    jumpBoostNode.querySelector('span').textContent = String(jumpBoosts);
    announce('GÖKYÜZÜ SIÇRAYIŞI!');
  } else {
    jumpVelocity = 10.5;
  }
  playSound('jump');
}

function handleKey(event) {
  if (['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Space'].includes(event.code)) event.preventDefault();
  if (event.code === 'ArrowLeft' || event.code === 'KeyA') moveLane(-1);
  if (event.code === 'ArrowRight' || event.code === 'KeyD') moveLane(1);
  if (event.code === 'ArrowUp' || event.code === 'Space' || event.code === 'KeyW') jump();
}

window.addEventListener('keydown', handleKey);
playButton.addEventListener('click', () => {
  if (status === 'paused') {
    status = 'running';
    overlay.classList.add('hidden');
    pauseButton.textContent = 'Ⅱ';
    pauseButton.setAttribute('aria-label', 'Oyunu duraklat');
    return;
  }
  tagNode.textContent = 'GECE SENİN';
  titleNode.innerHTML = 'NEON<br><span>SPRINT</span>';
  descriptionNode.textContent = 'Pembe bloklardan şerit değiştirerek kaç, alçak bariyerlerin üzerinden zıpla. Kristalleri topla; üç enerjin var.';
  playButton.innerHTML = 'KOŞMAYA BAŞLA <span>↗</span>';
  resetGame();
});

soundButton.addEventListener('click', () => {
  setSoundEnabled(!soundEnabled);
});

pauseButton.addEventListener('click', () => {
  if (status !== 'running') return;
  status = 'paused';
  pauseButton.textContent = '▶';
  pauseButton.setAttribute('aria-label', 'Oyuna devam et');
  tagNode.textContent = 'BİR NEFES AL';
  titleNode.innerHTML = 'OYUN<br><span>DURAKLADI</span>';
  descriptionNode.textContent = `Skorun ${Math.floor(score)}. Hazır olduğunda kaldığın yerden devam et.`;
  playButton.innerHTML = 'DEVAM ET <span>↗</span>';
  overlay.classList.remove('hidden');
});

continueButton.addEventListener('click', async () => {
  continueButton.disabled = true;
  continueButton.textContent = 'REKLAM YÜKLENİYOR...';
  try {
    await showRewardedContinue();
    continueUsed = true;
    lives = 1;
    livesNode.textContent = '♥ ♡ ♡';
    invulnerable = 2;
    for (const item of objects) scene.remove(item.mesh);
    objects.length = 0;
    status = 'running';
    overlay.classList.add('hidden');
    continueButton.hidden = true;
    announce('BİR ŞANS DAHA!');
  } catch (error) {
    announce(error.message || 'Reklam şu anda kullanılamıyor.');
  } finally {
    continueButton.disabled = false;
    continueButton.textContent = 'REKLAMLA DEVAM ET';
  }
});

rewardLifeButton.addEventListener('click', async () => {
  rewardLifeButton.disabled = true;
  rewardLifeButton.textContent = 'REKLAM YÜKLENİYOR...';
  try {
    await showRewardedContinue();
    continueUsed = true;
    lives = Math.min(3, lives + 1);
    livesNode.textContent = `${'♥ '.repeat(lives)}${'♡ '.repeat(3 - lives)}`.trim();
    rewardLifeButton.hidden = true;
    announce('+1 ENERJİ');
  } catch (error) {
    announce(error.message || 'Reklam şu anda kullanılamıyor.');
  } finally {
    rewardLifeButton.disabled = false;
    rewardLifeButton.innerHTML = '▶ &nbsp; REKLAMLA +1 CAN';
  }
});

let pointerStart = null;
renderer.domElement.addEventListener('pointerdown', event => {
  pointerStart = { x: event.clientX, y: event.clientY };
});
renderer.domElement.addEventListener('pointerup', event => {
  if (!pointerStart || status !== 'running') { pointerStart = null; return; }
  const dx = event.clientX - pointerStart.x;
  const dy = event.clientY - pointerStart.y;
  if (Math.max(Math.abs(dx), Math.abs(dy)) > 22) {
    if (Math.abs(dx) > Math.abs(dy)) {
      if (controlMode !== 'tilt') moveLane(dx > 0 ? 1 : -1);
    }
    else if (dy < 0) jump();
  } else if (event.clientY < innerHeight * .74) {
    jump();
  }
  pointerStart = null;
});


// Ekrana dokunur dokunmaz oyunu başlat (menü ve oyun sonu ekranı)
container.addEventListener('pointerdown', event => {
  if (status !== 'menu' && status !== 'over') return;
  if (status === 'over' && performance.now() - overAt < 900) return;
  if (event.target.closest('button, a, input, label, form, aside, .topbar, .stats')) return;
  playButton.click();
  pointerStart = null;
});

const clock = new THREE.Clock();

// NEON SPRINT 3D - ADAPTIVE GRAPHICS
let adaptiveLastCheck = 0;
let adaptiveFrames = 0;
let adaptivePixelRatio = 0;
let adaptiveStableTime = 0;

function updateAdaptiveGraphics(timestamp) {
  adaptiveFrames++;

  if (!adaptiveLastCheck) {
    adaptiveLastCheck = timestamp;
    return;
  }

  const elapsed = timestamp - adaptiveLastCheck;

  if (elapsed < 2000) return;

  const actualFPS = adaptiveFrames * 1000 / elapsed;
  const maxRatio = Math.min(
    window.devicePixelRatio || 1,
    isLowPowerScreen() ? 1.5 : 2
  );

  let currentRatio = renderer.getPixelRatio();

  if (actualFPS < 48) {
    currentRatio = Math.max(0.75, currentRatio - 0.15);
    adaptiveStableTime = 0;
  } else if (actualFPS >= 56) {
    adaptiveStableTime += elapsed;

    if (adaptiveStableTime >= 8000) {
      currentRatio = Math.min(maxRatio, currentRatio + 0.05);
      adaptiveStableTime = 0;
    }
  } else {
    adaptiveStableTime = 0;
  }

  if (Math.abs(currentRatio - renderer.getPixelRatio()) > 0.01) {
    adaptivePixelRatio = currentRatio;
    renderer.setPixelRatio(currentRatio);
    renderer.setSize(window.innerWidth, window.innerHeight, false);
  }

  adaptiveFrames = 0;
  adaptiveLastCheck = timestamp;
}

let animTime = 0;
function animate() {
  requestAnimationFrame(animate);
  const dt = Math.min(clock.getDelta(), .04);
  animTime += dt;
  if (status === 'running') {
    elapsed += dt;
    invulnerable = Math.max(0, invulnerable - dt);
    speed = Math.min(35, (16 + elapsed * .22)+(level-1)*0.05);
    score += dt * speed * 1.35;
    scoreNode.textContent = String(Math.floor(score)).padStart(5, '0');
    const newLevel = Math.floor(score / 1200) + 1;
    if (newLevel > level) {
      level = newLevel;
      levelNode.textContent = String(level).padStart(2, '0');
      store.updateHighestLevel(level);
      setThemeForLevel(level);
      announce(`SEVİYE ${level} · HIZ ARTIYOR`);
      playSound('gem');
    }
    levelProgressNode.style.width = `${(score % 1200) / 12}%`;
    rewardLifeButton.hidden = !Capacitor.isNativePlatform() || level < 3 || lives >= 3 || continueUsed;

    spawnIn -= dt;
    if (spawnIn <= 0) {
      spawnPattern();
      spawnIn = Math.max(.95, 1.55 - elapsed * .007) + Math.random() * .48;
    }

    runner.root.position.x = THREE.MathUtils.damp(runner.root.position.x, targetX, 12, dt);
    runner.root.rotation.z = THREE.MathUtils.damp(runner.root.rotation.z, (targetX - runner.root.position.x) * -.08, 12, dt);
    if (runner.root.position.y > .001 || jumpVelocity > 0) {
      runner.root.position.y += jumpVelocity * dt;
      jumpVelocity -= 25 * dt;
      if (runner.root.position.y <= 0) {
        runner.root.position.y = 0;
        jumpVelocity = 0;
      }
    }
    const stride = Math.sin(animTime * 13);
    const airborne = runner.root.position.y > .06;
    const onBoard = runner.board.visible;
    if (onBoard) {
      runner.legs[0].rotation.x = -.08;
      runner.legs[1].rotation.x = .08;
      runner.shins[0].rotation.x = .12;
      runner.shins[1].rotation.x = .12;
      runner.arms[0].rotation.x = -.18;
      runner.arms[1].rotation.x = .18;
      runner.torso.rotation.y = 0;
      runner.torso.position.y = 1.02;
    } else if (airborne) {
      runner.legs[0].rotation.x = -.8;
      runner.legs[1].rotation.x = .3;
      runner.shins[0].rotation.x = 1.0;
      runner.shins[1].rotation.x = .7;
      runner.arms[0].rotation.x = -1.15 + stride * .08;
      runner.arms[1].rotation.x = -.95 - stride * .08;
      runner.torso.rotation.y = 0;
      runner.torso.position.y = 1.02;
    } else {
      runner.legs[0].rotation.x = stride * .72;
      runner.legs[1].rotation.x = -stride * .72;
      runner.shins[0].rotation.x = Math.max(0, runner.legs[0].rotation.x) * 1.5 + .12;
      runner.shins[1].rotation.x = Math.max(0, runner.legs[1].rotation.x) * 1.5 + .12;
      runner.arms[0].rotation.x = -stride * .7 - .15;
      runner.arms[1].rotation.x = stride * .7 - .15;
      runner.torso.rotation.y = stride * .09;
      runner.torso.position.y = 1.02 + Math.abs(stride) * .028;
    }
    for (let i = 0; i < runner.flames.length; i++) {
      runner.flames[i].scale.set(1, (airborne ? 2.1 : 1.1) * (1 + Math.sin(animTime * 38 + i * 2) * .25), 1);
    }
    runner.root.visible = invulnerable <= 0 || Math.floor(animTime * 14) % 2 === 0;

    for (const mark of laneMarks) {
      mark.position.z += speed * dt;
      if (mark.position.z > 10) mark.position.z -= 90;
    }
    for (const light of edgeLights) {
      light.position.z += speed * dt;
      if (light.position.z > 10) light.position.z -= 96;
    }
    for (const gate of gates) {
      gate.position.z += speed * dt * .72;
      if (gate.position.z > 10) gate.position.z -= 144;
    }
    for (const building of buildings) {
      building.mesh.position.z += speed * dt * .34;
      if (building.mesh.position.z > 22) building.mesh.position.z -= 145;
    }

    for (let i = objects.length - 1; i >= 0; i--) {
      const item = objects[i];
      item.mesh.position.z += speed * dt;
      if (item.isGem || item.isJumpBoost) {
        item.mesh.rotation.y += dt * 2.8;
        item.mesh.rotation.x += dt * .9;
        item.mesh.position.y = (item.isJumpBoost ? 1.08 : item.height) + Math.sin(animTime * 3 + i) * .12;
      }
      if (!item.isGem && !item.isJumpBoost && !item.hit && item.mesh.position.z >= 2.35 &&
          Math.abs(item.mesh.position.x - runner.root.position.x) < 1.02) {
        const hit = item.kind === 'block' || runner.root.position.y < .82;
        item.hit = true;
        if (hit) takeHit();
        if (hit) vibrate(45);
        if (status === 'over') break;
      }
      if (item.mesh.position.z > 4.7) {
        scene.remove(item.mesh);
        objects.splice(i, 1);
        continue;
      }
      if (item.isJumpBoost && !item.hit && Math.abs(item.mesh.position.z - 3) < .75 &&
          Math.abs(item.mesh.position.x - runner.root.position.x) < .9 &&
          Math.abs(item.mesh.position.y - (runner.root.position.y + 1.05)) < 1) {
        item.hit = true;
        jumpBoosts = Math.min(2, jumpBoosts + 1);
        jumpBoostNode.hidden = false;
        jumpBoostNode.querySelector('span').textContent = String(jumpBoosts);
        score += 100;
        playSound('gem');
        announce('ZIPLAMA AYAKKABISI ALINDI');
        scene.remove(item.mesh);
        objects.splice(i, 1);
        continue;
      }
      if (item.isGem && !item.hit && Math.abs(item.mesh.position.z - 3) < .75 &&
          Math.abs(item.mesh.position.x - runner.root.position.x) < .9 &&
          Math.abs(item.mesh.position.y - (runner.root.position.y + 1.05)) < 1) {
        item.hit = true;
        gems++;
        score += 50;
        store.addEarnedCrystals();
        playSound('gem');
        vibrate(12);
        announce('+1 KRİSTAL');
        scene.remove(item.mesh);
        objects.splice(i, 1);
      }
    }
  } else {
    runner.root.position.y = Math.abs(Math.sin(animTime * 2)) * .035;
    runner.legs[0].rotation.x = Math.sin(animTime * 2) * .04;
    runner.legs[1].rotation.x = -Math.sin(animTime * 2) * .04;
    runner.shins[0].rotation.x = .08;
    runner.shins[1].rotation.x = .08;
    runner.arms[0].rotation.x = Math.sin(animTime * 2) * .05;
    runner.arms[1].rotation.x = -Math.sin(animTime * 2) * .05;
    runner.torso.rotation.y = Math.sin(animTime * 1.1) * .06;
    runner.torso.position.y = 1.02 + Math.sin(animTime * 2) * .008;
    for (const flame of runner.flames) flame.scale.set(1, .45 + Math.sin(animTime * 20) * .08, 1);
  }

  updateTheme(dt);
  camera.position.x = THREE.MathUtils.damp(camera.position.x, runner.root.position.x * .2, 2.5, dt);
  camera.position.y = 5.3 + runner.root.position.y * .58 + Math.sin(animTime * (status === 'running' ? 13 : 1.2)) * (status === 'running' ? .025 : .04);
  camera.lookAt(runner.root.position.x * .13, 1.05 + runner.root.position.y * .58, -3);
  if (shake > 0) {
    camera.position.x += (Math.random() - .5) * shake;
    shake *= .88;
  }
  cyanLight.position.z = -6 + Math.sin(animTime * .4) * 2;
  purpleLight.position.z = -13 + Math.cos(animTime * .35) * 2;
  renderer.render(scene, camera);
}
animate();

function resizeGame() {
  camera.aspect = innerWidth / innerHeight;
  camera.updateProjectionMatrix();
  const lowPowerScreen = isLowPowerScreen();
  renderer.setPixelRatio(Math.min(devicePixelRatio, lowPowerScreen ? 1.35 : 1.7));
  renderer.shadowMap.enabled = !lowPowerScreen;
  keyLight.castShadow = !lowPowerScreen;
  renderer.setSize(innerWidth, innerHeight);
}
window.addEventListener('resize', resizeGame);
window.addEventListener('orientationchange', () => requestAnimationFrame(resizeGame));
screen.orientation?.addEventListener('change', () => requestAnimationFrame(resizeGame));


// ============================================
// NEON SPRINT 3D - GRAFİK KALİTESİ GELİŞTİRMESİ
// Mevcut oyun sistemlerine ve kontrollere dokunmaz.
// ============================================

(function upgradeGraphics() {
  // Görüntü kalitesi
  renderer.setPixelRatio(
    Math.min(window.devicePixelRatio || 1, isLowPowerScreen() ? 1.5 : 2)
  );

  renderer.outputColorSpace = THREE.SRGBColorSpace;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.08;

  // Yumuşak gölgeler
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;

  keyLight.castShadow = true;
  keyLight.shadow.mapSize.set(
    isLowPowerScreen() ? 1024 : 2048,
    isLowPowerScreen() ? 1024 : 2048
  );

  keyLight.shadow.camera.left = -22;
  keyLight.shadow.camera.right = 22;
  keyLight.shadow.camera.top = 22;
  keyLight.shadow.camera.bottom = -22;
  keyLight.shadow.camera.near = 0.5;
  keyLight.shadow.camera.far = 90;
  keyLight.shadow.bias = -0.00015;
  keyLight.shadow.normalBias = 0.025;
  keyLight.shadow.radius = 5;
  keyLight.shadow.camera.updateProjectionMatrix();

  // Sahne genelinde gölge ayarları
  scene.traverse((object) => {
    if (!object.isMesh) return;

    object.castShadow = true;
    object.receiveShadow = true;

    if (object.material) {
      const materials = Array.isArray(object.material)
        ? object.material
        : [object.material];

      materials.forEach((material) => {
        if (material.isMeshStandardMaterial ||
            material.isMeshPhysicalMaterial) {
          material.needsUpdate = true;
        }
      });
    }
  });

  // Daha doğal ortam ışığı
  const fillLight = new THREE.DirectionalLight('#d7e8ff', 0.85);
  fillLight.position.set(7, 8, 4);
  scene.add(fillLight);

  const rimLight = new THREE.DirectionalLight('#9b80ff', 1.1);
  rimLight.position.set(0, 5, -12);
  scene.add(rimLight);

  const frontLight = new THREE.PointLight('#b9fff2', 9, 18, 2);
  frontLight.position.set(0, 3, 5);
  scene.add(frontLight);

  // Yol materyali
  mats.road.roughness = 0.94;
  mats.road.metalness = 0.08;

  // Neon materyaller
  mats.cyan.roughness = 0.28;
  mats.cyan.metalness = 0.32;
  mats.cyan.emissiveIntensity = 0.8;

  mats.purple.roughness = 0.3;
  mats.purple.metalness = 0.28;
  mats.purple.emissiveIntensity = 0.65;

  mats.gold.roughness = 0.25;
  mats.gold.metalness = 0.62;

  mats.white.roughness = 0.24;

  // Karakterin gölgeleri
  runner.root.traverse((object) => {
    if (object.isMesh) {
      object.castShadow = true;
      object.receiveShadow = true;
    }
  });

  // Binaların gölgeleri
  buildings.forEach(({ mesh }) => {
    mesh.traverse((object) => {
      if (object.isMesh) {
        object.castShadow = true;
        object.receiveShadow = true;
      }
    });
  });

  // Daha pürüzsüz ay
  moon.geometry.dispose();
  moon.geometry = new THREE.SphereGeometry(3.2, 48, 32);

  // Ekran boyutu değiştiğinde grafik ayarlarını koru
  window.addEventListener('resize', () => {
    renderer.setPixelRatio(
      Math.min(window.devicePixelRatio || 1, isLowPowerScreen() ? 1.5 : 2)
    );

    renderer.shadowMap.enabled = true;
    keyLight.castShadow = true;

    renderer.setSize(window.innerWidth, window.innerHeight);
  });

  console.log('NEON SPRINT 3D: Grafik geliştirmeleri etkin.');
})();
