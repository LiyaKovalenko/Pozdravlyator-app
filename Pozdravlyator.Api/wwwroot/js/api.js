// Небольшая обёртка над fetch для общения с ASP.NET Core API (/api/people/...).
// Используется всеми страницами: index.html, all.html, edit.html.

const API_BASE = "/api/people";

async function parseErrorResponse(res) {
  try {
    const data = await res.json();
    if (data.message) return data.message;
    if (data.title) return data.title;
    if (data.errors) return Object.values(data.errors).flat().join(" ");
  } catch {
    // тело не JSON - игнорируем
  }
  return `Ошибка запроса (${res.status})`;
}

async function apiGet(path) {
  const res = await fetch(API_BASE + path);
  if (!res.ok) throw new Error(await parseErrorResponse(res));
  return res.json();
}

async function apiSend(method, path, formData) {
  const res = await fetch(API_BASE + path, { method, body: formData });
  if (!res.ok) throw new Error(await parseErrorResponse(res));
  if (res.status === 204) return null;
  return res.json();
}

async function apiDelete(path) {
  const res = await fetch(API_BASE + path, { method: "DELETE" });
  if (!res.ok) throw new Error(await parseErrorResponse(res));
}

function formatBirthDate(isoDate) {
  const d = new Date(isoDate + "T00:00:00");
  return d.toLocaleDateString("ru-RU", { day: "numeric", month: "long" });
}

function initials(fullName) {
  return fullName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0].toUpperCase())
    .join("");
}

function daysLabel(days) {
  if (days === 0) return "сегодня!";
  if (days === 1) return "завтра";
  const mod10 = days % 10;
  const mod100 = days % 100;
  let word = "дней";
  if (mod100 < 11 || mod100 > 14) {
    if (mod10 === 1) word = "день";
    else if (mod10 >= 2 && mod10 <= 4) word = "дня";
  }
  return `через ${days} ${word}`;
}

// Строит карточку одного именинника. options.showManageLinks добавляет
// ссылки "Редактировать" / "Удалить" (используется на странице "Все ДР").
function createPersonCard(person, options = {}) {
  const card = document.createElement("div");
  card.className = "person-card";
  if (person.isToday) card.classList.add("is-today");
  if (options.dimPast && person.alreadyCelebratedThisYear && !person.isToday) {
    card.classList.add("is-past");
  }

  const avatarWrap = document.createElement("div");
  if (person.photoUrl) {
    const img = document.createElement("img");
    img.className = "avatar";
    img.src = person.photoUrl;
    img.alt = person.fullName;
    avatarWrap.appendChild(img);
  } else {
    const placeholder = document.createElement("div");
    placeholder.className = "avatar";
    placeholder.textContent = initials(person.fullName) || "🎂";
    avatarWrap.appendChild(placeholder);
  }
  card.appendChild(avatarWrap);

  const info = document.createElement("div");
  info.className = "person-info";

  const h3 = document.createElement("h3");
  h3.textContent = person.fullName;
  info.appendChild(h3);

  const dateLine = document.createElement("div");
  dateLine.className = "person-meta";
  dateLine.textContent = `${formatBirthDate(person.birthDate)} · исполнится ${person.turningAge}`;
  info.appendChild(dateLine);

  const daysLine = document.createElement("div");
  daysLine.className = "person-meta";
  daysLine.textContent = person.isToday
    ? "🎉 Сегодня день рождения!"
    : daysLabel(person.daysUntilBirthday).replace(/^./, (c) => c.toUpperCase());
  info.appendChild(daysLine);

  if (person.group) {
    const badge = document.createElement("span");
    badge.className = "badge group";
    badge.textContent = person.group;
    info.appendChild(badge);
  }

  if (person.notes) {
    const notes = document.createElement("div");
    notes.className = "person-meta";
    notes.textContent = person.notes;
    info.appendChild(notes);
  }

  if (options.showManageLinks) {
    const actions = document.createElement("div");
    actions.className = "person-actions";

    const editLink = document.createElement("a");
    editLink.className = "btn edit";
    editLink.href = `edit.html?id=${person.id}`;
    editLink.textContent = "Редактировать";
    actions.appendChild(editLink);

    const deleteBtn = document.createElement("button");
    deleteBtn.className = "btn delete";
    deleteBtn.textContent = "Удалить";
    deleteBtn.addEventListener("click", () => options.onDelete?.(person));
    actions.appendChild(deleteBtn);

    info.appendChild(actions);
  }

  card.appendChild(info);
  return card;
}

function showError(container, message) {
  container.innerHTML = "";
  const banner = document.createElement("div");
  banner.className = "error-banner";
  banner.textContent = message;
  container.appendChild(banner);
}
