const form = document.querySelector('#upload-form');
const status = document.querySelector('#status');
const listStatus = document.querySelector('#list-status');
const uploadButton = document.querySelector('#upload');

function formatSize(bytes) {
  return bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} КБ` : `${(bytes / 1024 / 1024).toFixed(2)} МБ`;
}

async function loadFiles() {
  listStatus.textContent = 'Загрузка списка…';
  try {
    const response = await fetch('/api/files');
    if (!response.ok) throw new Error('Не удалось получить список файлов.');
    const files = await response.json();
    document.querySelector('#count').textContent = files.length;
    document.querySelector('#files').replaceChildren(...files.map(file => {
      const item = document.createElement('li');
      const description = document.createElement('div');
      const name = document.createElement('strong');
      name.textContent = file.fileName;
      const size = document.createElement('span');
      size.textContent = formatSize(file.size);
      description.append(name, size);
      const link = document.createElement('a');
      link.href = `/api/files/${encodeURIComponent(file.id)}`;
      link.textContent = 'Скачать ↓';
      item.append(description, link);
      return item;
    }));
    listStatus.textContent = files.length ? '' : 'Здесь появятся твои файлы. Загрузи первый выше.';
  } catch (error) {
    listStatus.textContent = error.message;
  }
}

form.addEventListener('submit', async event => {
  event.preventDefault();
  uploadButton.disabled = true;
  status.textContent = 'Загружаем…';
  try {
    const response = await fetch('/api/files', { method: 'POST', body: new FormData(form) });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error || result.detail || result.title || 'Ошибка загрузки.');
    status.textContent = `Файл «${result.fileName}» загружен.`;
    form.reset();
    await loadFiles();
  } catch (error) {
    status.textContent = error.message;
  } finally {
    uploadButton.disabled = false;
  }
});
document.querySelector('#refresh').addEventListener('click', loadFiles);
loadFiles();
