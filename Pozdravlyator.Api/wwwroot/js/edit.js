// Логика страницы добавления/редактирования записи.
// Если в адресе есть ?id=5 - это редактирование, иначе - добавление новой записи.

const params = new URLSearchParams(window.location.search);
const personId = params.get("id");
const isEditMode = personId !== null;

const form = document.getElementById("personForm");
const formTitle = document.getElementById("formTitle");
const errorContainer = document.getElementById("errorContainer");
const submitBtn = document.getElementById("submitBtn");

const fullNameInput = document.getElementById("fullName");
const birthDateInput = document.getElementById("birthDate");
const groupInput = document.getElementById("group");
const notesInput = document.getElementById("notes");
const photoInput = document.getElementById("photo");
const photoPreview = document.getElementById("photoPreview");
const removePhotoLabel = document.getElementById("removePhotoLabel");
const removePhotoCheckbox = document.getElementById("removePhoto");

photoInput.addEventListener("change", () => {
  const file = photoInput.files[0];
  if (!file) return;
  photoPreview.src = URL.createObjectURL(file);
  photoPreview.style.display = "block";
  removePhotoCheckbox.checked = false;
});

async function init() {
  if (!isEditMode) return;

  formTitle.textContent = "Редактировать запись";
  submitBtn.textContent = "Сохранить изменения";

  try {
    const person = await apiGet(`/${personId}`);
    fullNameInput.value = person.fullName;
    birthDateInput.value = person.birthDate;
    groupInput.value = person.group ?? "";
    notesInput.value = person.notes ?? "";

    if (person.photoUrl) {
      photoPreview.src = person.photoUrl;
      photoPreview.style.display = "block";
      removePhotoLabel.style.display = "flex";
    }
  } catch (err) {
    showError(errorContainer, "Не удалось загрузить запись: " + err.message);
    form.style.display = "none";
  }
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  errorContainer.innerHTML = "";

  const formData = new FormData();
  formData.append("fullName", fullNameInput.value.trim());
  formData.append("birthDate", birthDateInput.value);
  formData.append("group", groupInput.value.trim());
  formData.append("notes", notesInput.value.trim());
  if (photoInput.files[0]) {
    formData.append("photo", photoInput.files[0]);
  }
  if (isEditMode && removePhotoCheckbox.checked) {
    formData.append("removePhoto", "true");
  }

  submitBtn.disabled = true;
  try {
    if (isEditMode) {
      await apiSend("PUT", `/${personId}`, formData);
    } else {
      await apiSend("POST", "", formData);
    }
    window.location.href = "all.html";
  } catch (err) {
    showError(errorContainer, "Не удалось сохранить запись: " + err.message);
    submitBtn.disabled = false;
  }
});

init();
