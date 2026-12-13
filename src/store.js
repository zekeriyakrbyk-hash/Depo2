import { getCrystalProducts, purchaseCrystalProduct } from './purchases.js';

const cosmetics = [
  { id: 'character_nova', slot: 'character', name: 'Kıvılcım', icon: '✦', description: 'Başlangıç karakterin', cost: 0, level: 1, earlyCost: 0 },
  { id: 'hat_park', slot: 'hat', name: 'Şehir şapkası', icon: '⌂', description: 'Ucuz ve sade başlangıç şapkası', cost: 25, level: 1, earlyCost: 40 },
  { id: 'jacket_park', slot: 'jacket', name: 'Günlük ince ceket', icon: '▰', description: 'Temel renkli koşu ceketi', cost: 35, level: 1, earlyCost: 55 },
  { id: 'shoes_park', slot: 'shoes', name: 'Basit koşu ayakkabısı', icon: '⌁', description: 'Yeni başlayanlar için hafif ayakkabı', cost: 30, level: 1, earlyCost: 50 },
  { id: 'hat_cap', slot: 'hat', name: 'Günlük şapka', icon: '⌂', description: 'Sade, hafif bir siperlik', cost: 180, level: 2, earlyCost: 330 },
  { id: 'hat_beanie', slot: 'hat', name: 'Örgü bere', icon: '◒', description: 'Yumuşak dokulu şehir beresi', cost: 300, level: 4, earlyCost: 520 },
  { id: 'jacket_tide', slot: 'jacket', name: 'Kıyı ceketi', icon: '▰', description: 'Serin mavi-yeşil bir üst', cost: 420, level: 6, earlyCost: 720 },
  { id: 'shoes_mint', slot: 'shoes', name: 'Nane spor ayakkabı', icon: '⌁', description: 'Hafif ve rahat', cost: 520, level: 8, earlyCost: 900 },
  { id: 'character_sage', slot: 'character', name: 'Ada', icon: '✧', description: 'Adaçayı tonlarında yeni bir koşucu', cost: 800, level: 10, earlyCost: 1400 },
  { id: 'jacket_clay', slot: 'jacket', name: 'Kil rengi kazak', icon: '▰', description: 'Sıcak, sade bir kazak', cost: 950, level: 12, earlyCost: 1600 },
  { id: 'shoes_amber', slot: 'shoes', name: 'Kehribar spor ayakkabı', icon: '⌁', description: 'Sıcak tonlu günlük ayakkabı', cost: 1100, level: 15, earlyCost: 1900 },
  { id: 'board_moon', slot: 'board', name: 'Ay kaykayı', icon: '▱', description: 'Koşuna küçük bir kaykay dokunuşu', cost: 1500, level: 18, earlyCost: 2500 },
  { id: 'character_dusk', slot: 'character', name: 'Alacakaranlık', icon: '✦', description: 'Sıcak tonlarda farklı bir karakter', cost: 2000, level: 22, earlyCost: 3400 },
];

const dailyOutfits = [
  { id: 'daily_cap', slot: 'hat', name: 'Günün siperliği', icon: '⌂', description: 'Bugün kullanabileceğin sade bir şapka', color: '#91b5a8' },
  { id: 'daily_jacket', slot: 'jacket', name: 'Günün kazağı', icon: '▰', description: 'Bugün kullanabileceğin sade bir kazak', color: '#a99aaf' },
  { id: 'daily_shoes', slot: 'shoes', name: 'Günün ayakkabısı', icon: '⌁', description: 'Bugün kullanabileceğin sade ayakkabı', color: '#c4aa78' },
];
const packs = [
  { id: 'neon_crystals_200', label: '200 kristal', suggestedPrice: '25 TL' },
  { id: 'neon_crystals_450', label: '450 kristal', suggestedPrice: '50 TL' },
  { id: 'neon_crystals_1000', label: '1.000 kristal', suggestedPrice: '100 TL' },
  { id: 'neon_crystals_1650', label: '1.650 kristal', suggestedPrice: '150 TL' },
];
const defaultEquipment = {
  character: 'character_nova',
  hat: 'none',
  jacket: 'none',
  shoes: 'none',
  board: 'none',
};
const keys = {
  wallet: 'neon-sprint-3d-crystals',
  owned: 'neon-sprint-3d-owned-cosmetics',
  equipped: 'neon-sprint-3d-equipped-cosmetics',
  dailyClaim: 'neon-sprint-3d-daily-claim',
  dailyTrial: 'neon-sprint-3d-daily-trial',
  appearance: 'neon-sprint-3d-free-appearance',
  highestLevel: 'neon-sprint-3d-highest-level',
};
const defaultAppearance = { gender: 'female', face: 'medium', hair: 'short' };
const faceTones = { light: '#e8c9aa', medium: '#c99570', warm: '#a96f51', deep: '#704735' };
const appearanceLabels = {
  gender: { female: 'Kadın', male: 'Erkek' },
  face: { light: 'Açık ten', medium: 'Orta ten', warm: 'Sıcak ten', deep: 'Koyu ten' },
  hair: { short: 'Kısa saç', long: 'Uzun saç', curly: 'Kıvırcık saç' },
};

function localDateKey(date = new Date()) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

function loadWallet() {
  const value = Number(localStorage.getItem(keys.wallet) || 0);
  return Number.isSafeInteger(value) && value >= 0 ? value : 0;
}

function loadOwned() {
  const stored = JSON.parse(localStorage.getItem(keys.owned) || '["character_nova"]');
  if (!Array.isArray(stored)) return ['character_nova'];
  return [...new Set(['character_nova', ...stored.filter(id => cosmetics.some(item => item.id === id))])];
}

function loadEquipment(owned, claimedDate, dailyTrial) {
  const stored = JSON.parse(localStorage.getItem(keys.equipped) || '{}');
  const equipped = { ...defaultEquipment };
  if (!stored || typeof stored !== 'object' || Array.isArray(stored)) return equipped;
  for (const [slot, id] of Object.entries(stored)) {
    const cosmetic = cosmetics.find(item => item.id === id && item.slot === slot);
    const activeTrial = dailyTrial?.date === localDateKey() &&
      claimedDate === dailyTrial.date && dailyTrial.slot === slot &&
      dailyOutfits.some(item => item.id === id && item.id === dailyTrial.id && item.slot === slot);
    if ((cosmetic && owned.includes(id)) || activeTrial) equipped[slot] = id;
  }
  if (dailyTrial && dailyTrial.date !== localDateKey() &&
      stored[dailyTrial.slot] === dailyTrial.id && defaultEquipment[dailyTrial.slot]) {
    const previous = cosmetics.find(item => item.id === dailyTrial.previous && item.slot === dailyTrial.slot);
    equipped[dailyTrial.slot] = previous && owned.includes(previous.id) ? previous.id : defaultEquipment[dailyTrial.slot];
  }
  return equipped;
}

export function createStore({ onAppearanceChange, onWalletChange }) {
  let wallet = loadWallet();
  let owned = loadOwned();
  let claimedDate = localStorage.getItem(keys.dailyClaim);
  let dailyTrial = JSON.parse(localStorage.getItem(keys.dailyTrial) || 'null');
  let equipped = loadEquipment(owned, claimedDate, dailyTrial);
  const savedAppearance = JSON.parse(localStorage.getItem(keys.appearance) || 'null');
  let appearance = { ...defaultAppearance, ...(savedAppearance && typeof savedAppearance === 'object' ? savedAppearance : {}) };
  appearance.gender = appearance.gender === 'male' ? 'male' : 'female';
  appearance.face = Object.hasOwn(faceTones, appearance.face) ? appearance.face : defaultAppearance.face;
  appearance.hair = Object.hasOwn(appearanceLabels.hair, appearance.hair) ? appearance.hair : defaultAppearance.hair;
  const savedLevel = Number(localStorage.getItem(keys.highestLevel) || 1);
  let highestLevel = Number.isSafeInteger(savedLevel) && savedLevel > 0 ? savedLevel : 1;
  let packProducts = null;
  let buying = false;

  const panel = document.querySelector('#store-panel');
  const toggle = document.querySelector('#store-toggle');
  const close = document.querySelector('#store-close');
  const walletNode = document.querySelector('#wallet');
  const hudWallet = document.querySelector('#gems');
  const grid = document.querySelector('#store-grid');
  const packGrid = document.querySelector('#pack-grid');
  const message = document.querySelector('#store-message');
  const appearanceControls = document.querySelector('#appearance-controls');

  function persistWallet() {
    localStorage.setItem(keys.wallet, String(wallet));
    walletNode.textContent = `◇ ${wallet}`;
    hudWallet.textContent = `◇ ${wallet}`;
    onWalletChange(wallet);
  }

  function currentDailyOutfit() {
    const day = Math.floor(new Date().setHours(0, 0, 0, 0) / 86_400_000);
    return dailyOutfits[((day % dailyOutfits.length) + dailyOutfits.length) % dailyOutfits.length];
  }

  function getAppearance() {
    const activeTrial = dailyTrial?.date === localDateKey() && equipped[dailyTrial.slot] === dailyTrial.id
      ? dailyOutfits.find(item => item.id === dailyTrial.id)
      : null;
    return { ...equipped, ...appearance, dailyOutfit: activeTrial || null };
  }

  function renderAppearanceControls() {
    appearanceControls.replaceChildren();
    for (const [field, values] of Object.entries(appearanceLabels)) {
      const row = document.createElement('div');
      row.className = 'appearance-row';
      const label = document.createElement('span');
      label.textContent = field === 'gender' ? 'Görünüm' : field === 'face' ? 'Ten' : 'Saç';
      const choices = document.createElement('div');
      choices.className = 'appearance-choices';
      for (const [value, text] of Object.entries(values)) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = text;
        button.classList.toggle('selected', appearance[field] === value);
        button.addEventListener('click', () => {
          appearance[field] = value;
          localStorage.setItem(keys.appearance, JSON.stringify(appearance));
          onAppearanceChange(getAppearance());
          renderAppearanceControls();
        });
        choices.append(button);
      }
      row.append(label, choices);
      appearanceControls.append(row);
    }
  }

  function restoreExpiredDailyTrial() {
    if (!dailyTrial || dailyTrial.date === localDateKey()) return;
    if (equipped[dailyTrial.slot] === dailyTrial.id) {
      const previous = cosmetics.find(item => item.id === dailyTrial.previous && item.slot === dailyTrial.slot);
      equipped[dailyTrial.slot] = previous && owned.includes(previous.id) ? previous.id : defaultEquipment[dailyTrial.slot];
    }
    dailyTrial = null;
    localStorage.removeItem(keys.dailyTrial);
    localStorage.setItem(keys.equipped, JSON.stringify(equipped));
    onAppearanceChange(getAppearance());
    render();
  }

  function dailyClaimCard() {
    const today = localDateKey();
    const item = currentDailyOutfit();
    const card = document.createElement('section');
    card.className = 'daily-reward';
    const info = document.createElement('div');
    const icon = document.createElement('span');
    icon.className = 'item-icon';
    icon.textContent = item.icon;
    const copy = document.createElement('div');
    const heading = document.createElement('strong');
    heading.textContent = 'GÜNLÜK GİRİŞ ÖDÜLÜ';
    const description = document.createElement('p');
    description.textContent = `${item.name} · Bugün ücretsiz dene`;
    copy.append(heading, description);
    info.append(icon, copy);
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'daily-claim';
    if (claimedDate === today) {
      button.textContent = equipped[item.slot] === item.id ? 'TAKILI' : 'ALINDI';
      button.disabled = true;
    } else {
      button.textContent = 'ÖDÜLÜ AL';
      button.addEventListener('click', () => {
        claimedDate = today;
        localStorage.setItem(keys.dailyClaim, today);
        dailyTrial = {
          date: today,
          id: item.id,
          slot: item.slot,
          previous: equipped[item.slot],
        };
        localStorage.setItem(keys.dailyTrial, JSON.stringify(dailyTrial));
        equipped[item.slot] = item.id;
        localStorage.setItem(keys.equipped, JSON.stringify(equipped));
        onAppearanceChange(getAppearance());
        message.textContent = 'Günlük kıyafetin gece yarısına kadar kullanılabilir.';
        render();
      });
    }
    card.append(info, button);
    return card;
  }

  function renderCosmetics() {
    grid.replaceChildren();
    grid.append(dailyClaimCard());
    for (const item of cosmetics) {
      const card = document.createElement('article');
      card.className = `cosmetic-card${item.premium ? ' premium' : ''}`;
      const icon = document.createElement('span');
      icon.className = 'item-icon';
      icon.textContent = item.icon;
      const title = document.createElement('h3');
      title.textContent = item.name;
      const detail = document.createElement('p');
      const unlockedByLevel = highestLevel >= item.level;
      const price = unlockedByLevel ? item.cost : item.earlyCost;
      detail.textContent = `${item.description} · Seviye ${item.level}: ${item.cost} kristal · Erken: ${item.earlyCost}`;
      const button = document.createElement('button');
      button.type = 'button';
      button.className = item.level > highestLevel ? 'premium-item' : '';
      const isOwned = owned.includes(item.id);
      const isEquipped = equipped[item.slot] === item.id;
      if (isEquipped) {
        button.textContent = 'TAKILI';
        button.disabled = true;
      } else if (isOwned) {
        button.textContent = 'GİY';
        button.addEventListener('click', () => equip(item));
      } else {
        button.textContent = `◇ ${price} · ${unlockedByLevel ? 'AÇ' : 'ERKEN AÇ'}`;
        button.addEventListener('click', () => {
          const currentPrice = highestLevel >= item.level ? item.cost : item.earlyCost;
          if (wallet < currentPrice) {
            message.textContent = 'Kristalin yetmiyor. Google Play paketlerinden kristal alabilirsin.';
            document.querySelector('#crystal-packs').scrollIntoView({ behavior: 'smooth', block: 'nearest' });
            return;
          }
          wallet -= currentPrice;
          owned.push(item.id);
          if (dailyTrial?.slot === item.slot) {
            dailyTrial = null;
            localStorage.removeItem(keys.dailyTrial);
          }
          equipped[item.slot] = item.id;
          localStorage.setItem(keys.owned, JSON.stringify(owned));
          localStorage.setItem(keys.equipped, JSON.stringify(equipped));
          persistWallet();
          onAppearanceChange(getAppearance());
          message.textContent = `${item.name} açıldı ve giydirildi.`;
          renderCosmetics();
        });
      }
      card.append(icon, title, detail, button);
      grid.append(card);
    }
  }

  function renderPacks() {
    packGrid.replaceChildren();
    if (!packProducts) {
      const empty = document.createElement('div');
      empty.className = 'station-empty';
      empty.textContent = 'Kristal paketlerini görüntülemek için Android mağazası bağlantısı gerekir.';
      packGrid.append(empty);
      return;
    }
    const available = packs.filter(pack => packProducts.some(product => product.identifier === pack.id));
    if (available.length === 0) {
      const empty = document.createElement('div');
      empty.className = 'station-empty';
      empty.textContent = 'Google Play ve RevenueCat’te kristal paketleri henüz yapılandırılmamış.';
      packGrid.append(empty);
      return;
    }
    for (const pack of available) {
      const product = packProducts.find(item => item.identifier === pack.id);
      const card = document.createElement('div');
      card.className = 'pack-card';
      const title = document.createElement('strong');
      title.textContent = pack.label;
      const button = document.createElement('button');
      button.type = 'button';
      button.disabled = buying;
      button.textContent = product.priceString || 'Satın al';
      const priceNote = document.createElement('small');
      priceNote.textContent = `Hedef fiyat: ${pack.suggestedPrice} · tutarı Google Play belirler`;
      button.addEventListener('click', () => buyPack(pack.id));
      card.append(title, priceNote, button);
      packGrid.append(card);
    }
  }

  function render() {
    renderAppearanceControls();
    renderCosmetics();
    renderPacks();
  }

  function equip(item) {
    if (dailyTrial?.slot === item.slot) {
      dailyTrial = null;
      localStorage.removeItem(keys.dailyTrial);
    }
    equipped[item.slot] = item.id;
    localStorage.setItem(keys.equipped, JSON.stringify(equipped));
    onAppearanceChange(getAppearance());
    message.textContent = `${item.name} giydirildi.`;
    renderCosmetics();
  }

  async function buyPack(identifier) {
    if (buying) return;
    buying = true;
    message.textContent = 'Google Play satın alma penceresi açılıyor…';
    renderPacks();
    try {
      const crystals = await purchaseCrystalProduct(identifier);
      wallet += crystals;
      persistWallet();
      message.textContent = `${crystals} kristal hesabına eklendi.`;
    } catch (error) {
      message.textContent = error instanceof Error ? error.message : 'Satın alma tamamlanamadı.';
    } finally {
      buying = false;
      renderPacks();
      renderCosmetics();
    }
  }

  async function loadPacks() {
    if (packProducts) return;
    try {
      packProducts = await getCrystalProducts();
      renderPacks();
    } catch (error) {
      packGrid.replaceChildren();
      const notice = document.createElement('div');
      notice.className = 'station-empty';
      notice.textContent = error instanceof Error ? error.message : 'Kristal paketleri yüklenemedi.';
      packGrid.append(notice);
    }
  }

  function setOpen(open) {
    panel.hidden = !open;
    toggle.setAttribute('aria-expanded', String(open));
    if (open) loadPacks();
  }

  toggle.addEventListener('click', () => {
    const open = panel.hidden;
    document.querySelector('#settings-panel').hidden = true;
    document.querySelector('#settings-toggle').setAttribute('aria-expanded', 'false');
    document.querySelector('#radio-panel').hidden = true;
    document.querySelector('#radio-toggle').setAttribute('aria-expanded', 'false');
    setOpen(open);
  });
  close.addEventListener('click', () => setOpen(false));
  persistWallet();
  if (dailyTrial && dailyTrial.date !== localDateKey()) {
    localStorage.removeItem(keys.dailyTrial);
    dailyTrial = null;
    localStorage.setItem(keys.equipped, JSON.stringify(equipped));
  }
  onAppearanceChange(getAppearance());
  render();
  setInterval(restoreExpiredDailyTrial, 30_000);

  return {
    addEarnedCrystals(amount = 1) {
      if (!Number.isSafeInteger(amount) || amount <= 0) return;
      wallet += amount;
      persistWallet();
    },
    getWallet: () => wallet,
    updateHighestLevel(value) {
      if (!Number.isSafeInteger(value) || value <= highestLevel) return;
      highestLevel = value;
      localStorage.setItem(keys.highestLevel, String(highestLevel));
      renderCosmetics();
    },
  };
}
