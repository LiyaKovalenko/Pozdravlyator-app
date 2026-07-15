// Логика главной страницы: сегодняшние и ближайшие дни рождения.

const content = document.getElementById("content");
const daysSelect = document.getElementById("daysSelect");

async function loadUpcoming() {
  content.innerHTML = "<p class=\"empty-state\">Загрузка…</p>";
  try {
    const people = await apiGet(`/upcoming?days=${daysSelect.value}`);
    renderUpcoming(people);
  } catch (err) {
    showError(content, "Не удалось загрузить список: " + err.message);
  }
}

function renderUpcoming(people) {
  content.innerHTML = "";

  if (people.length === 0) {
    content.innerHTML = "<p class=\"empty-state\">В этот период дней рождения нет. Загляните позже или добавьте новую запись.</p>";
    return;
  }

  const today = people.filter((p) => p.isToday);
  const upcoming = people.filter((p) => !p.isToday);

  if (today.length > 0) {
    const title = document.createElement("h2");
    title.className = "section-title";
    title.textContent = "🎉 Сегодня";
    content.appendChild(title);

    const grid = document.createElement("div");
    grid.className = "card-grid";
    today.forEach((p) => grid.appendChild(createPersonCard(p)));
    content.appendChild(grid);
  }

  if (upcoming.length > 0) {
    const title = document.createElement("h2");
    title.className = "section-title";
    title.textContent = "Скоро";
    content.appendChild(title);

    const grid = document.createElement("div");
    grid.className = "card-grid";
    upcoming.forEach((p) => grid.appendChild(createPersonCard(p)));
    content.appendChild(grid);
  }
}

daysSelect.addEventListener("change", loadUpcoming);
loadUpcoming();
