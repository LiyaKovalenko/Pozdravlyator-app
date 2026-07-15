// Логика страницы "Все дни рождения": полный список, поиск, сортировка,
// редактирование и удаление записей.

const content = document.getElementById("content");
const searchInput = document.getElementById("searchInput");
const sortSelect = document.getElementById("sortSelect");

let allPeople = [];

async function loadAll() {
  content.innerHTML = "<p class=\"empty-state\">Загрузка…</p>";
  try {
    allPeople = await apiGet(`/?sort=${sortSelect.value}`);
    renderList();
  } catch (err) {
    showError(content, "Не удалось загрузить список: " + err.message);
  }
}

function renderList() {
  const query = searchInput.value.trim().toLowerCase();
  const filtered = query
    ? allPeople.filter(
        (p) =>
          p.fullName.toLowerCase().includes(query) ||
          (p.group && p.group.toLowerCase().includes(query))
      )
    : allPeople;

  content.innerHTML = "";

  if (filtered.length === 0) {
    content.innerHTML = allPeople.length === 0
      ? "<p class=\"empty-state\">Список пуст. Добавьте первую запись!</p>"
      : "<p class=\"empty-state\">Ничего не найдено.</p>";
    return;
  }

  const grid = document.createElement("div");
  grid.className = "card-grid";
  filtered.forEach((p) =>
    grid.appendChild(
      createPersonCard(p, {
        showManageLinks: true,
        dimPast: sortSelect.value === "birthday",
        onDelete: handleDelete,
      })
    )
  );
  content.appendChild(grid);
}

async function handleDelete(person) {
  if (!confirm(`Удалить запись «${person.fullName}»?`)) return;
  try {
    await apiDelete(`/${person.id}`);
    await loadAll();
  } catch (err) {
    alert("Не удалось удалить запись: " + err.message);
  }
}

searchInput.addEventListener("input", renderList);
sortSelect.addEventListener("change", loadAll);
loadAll();
