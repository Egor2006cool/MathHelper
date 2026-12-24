// =========================================================================
// Модуль: Домашние задания, работа над ошибками и свои задачи (homework.js)
// =========================================================================

function openHomeworkView() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    const hwTasks = student.activeHomework || [];
    if (hwTasks.length === 0) return alert("У ученика нет активных домашних заданий.");

    currentMode = 'homework';
    document.getElementById('hw-status-stat').innerText = `К проверке: ${hwTasks.length} заданий`;

    const list = document.getElementById('homework-tasks-list');
    list.innerHTML = '';

    const difficultyColors = { 'Базовый': '#10b981', 'Средний': '#f59e0b', 'Сложный': '#ef4444' };

    hwTasks.forEach((t, idx) => {
        const row = document.createElement('div');
        row.className = 'task-row';
        row.dataset.taskId = t.TaskId || t.taskId;

        const diff = t.Difficulty || t.difficulty || 'Средний';
        const diffColor = difficultyColors[diff] || '#64748b';

        row.innerHTML = `
            <div class="task-content">
                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px;">
                    <span style="font-size: 11px; color: var(--text-muted); font-weight: 600;">
                        [${t.Topic || t.topic || 'Без темы'}]
                    </span>
                    <span style="font-size: 11px; font-weight: 700; color: white; background: ${diffColor}; padding: 2px 8px; border-radius: 4px;">
                        ${diff}
                    </span>
                </div>
                <div class="task-question-text"><strong>№${idx + 1}.</strong> ${escapeHtml(t.Question || t.question)}</div>
                <details class="task-solution-details">
                    <summary class="task-solution-summary">🔍 Показать решение и ответ</summary>
                    ${renderStructuredSolutionHtml(t)}
                </details>
            </div>
            <div class="task-actions">
                <div style="display: flex; gap: 8px;">
                    <button type="button" class="btn-hw-check correct" onclick="toggleHwCheck(this, true)">✅ Верно</button>
                    <button type="button" class="btn-hw-check incorrect" onclick="toggleHwCheck(this, false)">❌ Неверно</button>
                </div>
            </div>
        `;
        list.appendChild(row);
    });

    updateViewVisibility();
    if (typeof triggerMathJax === 'function') triggerMathJax([list]);
}

function closeHomeworkView() {
    currentMode = 'dashboard';
    updateViewVisibility();
    renderTopicsGridOnly();
}

function toggleHwCheck(btn, isCorrect) {
    const parent = btn.closest('.task-actions');
    const btnCorrect = parent.querySelector('.btn-hw-check.correct');
    const btnIncorrect = parent.querySelector('.btn-hw-check.incorrect');

    if (isCorrect) {
        btnCorrect.classList.toggle('active');
        btnIncorrect.classList.remove('active');
    } else {
        btnIncorrect.classList.toggle('active');
        btnCorrect.classList.remove('active');
    }
}

async function submitCheckedHomework() {
    const rows = document.querySelectorAll('#homework-tasks-list .task-row');
    const checkItems = [];

    rows.forEach(row => {
        const isCorrectActive = row.querySelector('.btn-hw-check.correct.active');
        const isIncorrectActive = row.querySelector('.btn-hw-check.incorrect.active');

        if (isCorrectActive || isIncorrectActive) {
            checkItems.push({
                taskId: row.dataset.taskId,
                isCorrect: !!isCorrectActive
            });
        }
    });

    if (checkItems.length === 0) return alert("Отметьте результат хотя бы для одного задания ДЗ!");

    try {
        const updatedStudent = await ApiService.checkHomework(currentStudentId, checkItems);

        const localIdx = students.findIndex(s => s.id === currentStudentId);
        if (localIdx > -1) {
            students[localIdx] = updatedStudent;
            localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        }

        alert(`Успешно проверено заданий: ${checkItems.length}. Оценки в профиле обновлены!`);
        selectStudent(currentStudentId);
    } catch (err) {
        console.error(err);
        alert("Ошибка при сохранении результатов проверки ДЗ: " + err.message);
    }
}

async function copyActiveHomeworkForStudent() {
    const student = students.find(s => s.id === currentStudentId);
    const hwTasks = student ? (student.activeHomework || []) : [];

    if (hwTasks.length === 0) return alert("Нет заданий для копирования.");

    let messageText = `Домашнее задание для ${student.name}:\n\n`;
    hwTasks.forEach((t, index) => {
        const clean = formatMathForMessenger(t.Question || t.question);
        if (clean) messageText += `${index + 1}) ${clean}\n\n`;
    });

    messageText = messageText.trim();

    try {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(messageText);
        } else {
            const textArea = document.createElement("textarea");
            textArea.value = messageText;
            textArea.style.position = "fixed";
            textArea.style.left = "-9999px";
            document.body.appendChild(textArea);
            textArea.select();
            // @ts-ignore
            document['exec' + 'Command']('copy');
            document.body.removeChild(textArea);
        }
        alert("✅ Текст домашнего задания скопирован в буфер обмена!");
    } catch (e) {
        alert("Не удалось скопировать ДЗ в буфер.");
    }
}

// --- РЕЖИМ РАБОТЫ НАД ОШИБКАМИ ---
function openMistakesModal() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    document.getElementById('m-chk-gaveup').checked = true;
    document.getElementById('m-chk-5').checked = true;
    document.getElementById('m-chk-4').checked = true;
    document.getElementById('m-chk-3').checked = true;
    document.getElementById('m-chk-2').checked = false;

    updateMistakesCountPreview();
    document.getElementById('mistakes-filter-modal').showModal();
}

function getFilteredMistakesTasks() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student || !student.metrics) return [];

    const includeGaveUp = document.getElementById('m-chk-gaveup').checked;
    const include5 = document.getElementById('m-chk-5').checked;
    const include4 = document.getElementById('m-chk-4').checked;
    const include3 = document.getElementById('m-chk-3').checked;
    const include2 = document.getElementById('m-chk-2').checked;

    const matching = [];

    for (const [topicKey, metric] of Object.entries(student.metrics)) {
        if (!metric.tasks) continue;

        const meta = allCurriculumTopics.find(t => t.id === topicKey || t.name === topicKey);
        const displayTopicName = meta ? meta.name : topicKey;

        metric.tasks.forEach((t, originalIndex) => {
            let match = false;
            if (t.gaveUp && includeGaveUp) match = true;
            if (t.attempt === 5 && include5) match = true;
            if (t.attempt === 4 && include4) match = true;
            if (t.attempt === 3 && include3) match = true;
            if (t.attempt === 2 && include2) match = true;

            if (match) {
                matching.push({
                    ...t,
                    topicId: meta ? meta.id : topicKey,
                    topicName: displayTopicName,
                    taskOriginalIndex: originalIndex
                });
            }
        });
    }
    return matching;
}

function updateMistakesCountPreview() {
    const tasks = getFilteredMistakesTasks();
    const preview = document.getElementById('mistakes-preview-text');
    const btnStart = document.getElementById('btn-start-mistakes');
    preview.innerText = `Найдено подходящих заданий: ${tasks.length}`;

    if (tasks.length === 0) {
        btnStart.disabled = true;
        btnStart.style.opacity = '0.5';
    } else {
        btnStart.disabled = false;
        btnStart.style.opacity = '1';
    }
}

function startMistakesWorkout() {
    activeMistakeTasks = getFilteredMistakesTasks();
    document.getElementById('mistakes-filter-modal').close();

    currentMode = 'mistakes-workout';
    document.getElementById('mistakes-count-stat').innerText = `Отработка: ${activeMistakeTasks.length} заданий`;

    const listContainer = document.getElementById('mistakes-tasks-list');
    listContainer.innerHTML = '';

    activeMistakeTasks.forEach((t, idx) => {
        const row = document.createElement('div');
        row.className = 'task-row';
        row.dataset.mistakeIndex = idx;

        let prevResultLabel = t.gaveUp
            ? `<span class="badge-prev-result" style="background:#fee2e2; color:#b91c1c;">Было: Сдался ❌</span>`
            : `<span class="badge-prev-result" style="background:#fef3c7; color:#b45309;">Было: попытка ${t.attempt}</span>`;

        row.innerHTML = `
            <div class="task-content">
                <div style="display: flex; align-items: center; gap: 8px; margin-bottom: 6px;">
                    <span style="font-size: 11px; color: var(--text-muted); font-weight: 600;">[${t.topicName}]</span>
                    ${prevResultLabel}
                </div>
                <div class="task-question-text"><strong>№${idx + 1}.</strong> ${escapeHtml(t.Question || t.question)}</div>
                <details class="task-solution-details">
                    <summary class="task-solution-summary">🔍 Показать решение и ответ</summary>
                    ${renderStructuredSolutionHtml(t)}
                </details>
            </div>
            <div class="task-actions">
                <div class="attempts-group">
                    <button class="attempt-circle" data-attempt="1" title="1 попытка"></button>
                    <button class="attempt-circle" data-attempt="2" title="2 попытки"></button>
                    <button class="attempt-circle" data-attempt="3" title="3 попытки"></button>
                    <button class="attempt-circle" data-attempt="4" title="4 попытки"></button>
                    <button class="attempt-circle" data-attempt="5" title="5 попыток"></button>
                </div>
                <button class="give-up-btn">Сдался</button>
            </div>
        `;
        listContainer.appendChild(row);
    });

    listContainer.onclick = handleAttemptClick;
    updateViewVisibility();
    if (typeof triggerMathJax === 'function') triggerMathJax([listContainer]);
}

function closeMistakesWorkout() {
    currentMode = 'dashboard';
    updateViewVisibility();
    renderTopicsGridOnly();
}

async function saveMistakesResults() {
    const rows = document.querySelectorAll('#mistakes-tasks-list .task-row');
    const updateItems = [];

    rows.forEach(row => {
        const idx = parseInt(row.dataset.mistakeIndex);
        const activeCircle = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');

        if (activeCircle || gaveUp) {
            const taskRef = activeMistakeTasks[idx];
            updateItems.push({
                topicId: taskRef.topicId || taskRef.topicName,
                taskId: taskRef.taskId || taskRef.TaskId,
                attempt: activeCircle ? parseInt(activeCircle.dataset.attempt) : null,
                gaveUp: !!gaveUp
            });
        }
    });

    if (updateItems.length === 0) return alert("Отметьте новый результат хотя бы для одного задания!");

    try {
        const updatedStudent = await ApiService.saveMistakesRetry(currentStudentId, updateItems);

        const localIdx = students.findIndex(s => s.id === currentStudentId);
        if (localIdx > -1) {
            students[localIdx] = updatedStudent;
            localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        }

        alert(`Успешно! Обновлено заданий: ${updateItems.length}. История прогресса сохранена.`);
        closeMistakesWorkout();
        selectStudent(currentStudentId);
    } catch (err) {
        console.error(err);
        alert("Ошибка сохранения: " + err.message);
    }
}

// --- ПОЛЬЗОВАТЕЛЬСКИЕ ЗАДАНИЯ ---
function openCustomTasksModal() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return alert("Сначала выберите ученика!");

    document.getElementById('custom-tasks-textarea').value = '';
    document.querySelector('input[name="custom-task-type"][value="no-solution"]').checked = true;
    toggleCustomInputHelp();
    document.getElementById('custom-tasks-modal').showModal();
}

function toggleCustomInputHelp() {
    const type = document.querySelector('input[name="custom-task-type"]:checked').value;
    const label = document.getElementById('custom-input-label');
    const area = document.getElementById('custom-tasks-textarea');

    if (type === 'no-solution') {
        label.innerText = "Текст условий (каждое с новой строки или под номером 1, 2, 3...):";
        area.placeholder = "1. Решите уравнение 3x - 7 = 14\n2. Найдите площадь треугольника со сторонами 5, 5 и 6\n3. Вычислите значение выражения...";
    } else {
        label.innerText = "Текст заданий с решениями и ответами:";
        area.placeholder = "1. Решите уравнение 2x + 4 = 10\nРешение: 2x = 6, x = 3\nОтвет: 3\n\n2. Найдите гипотенузу треугольника с катетами 3 и 4\nРешение: по теореме Пифагора c = √(9+16) = 5\nОтвет: 5";
    }
}

function splitRawQuestions(text) {
    if (!text) return [];
    const hasNumbering = /(?:^|\n)(?:\d+[\.\)]|№\s*\d+[\.\)]?)\s+/.test(text);

    if (hasNumbering) {
        return text
            .split(/(?:^|\n)(?=(?:\d+[\.\)]|№\s*\d+[\.\)]?)\s+)/)
            .map(q => q.replace(/^(?:\d+[\.\)]|№\s*\d+[\.\)]?)\s*/, '').trim())
            .filter(q => q.length >= 5);
    }

    if (/\n\s*\n|\r\n\s*\r\n/.test(text)) {
        return text
            .split(/\n\s*\n|\r\n\s*\r\n/)
            .map(q => q.trim())
            .filter(q => q.length >= 5);
    }

    return text
        .split(/\r?\n/)
        .map(q => q.trim())
        .filter(q => q.length >= 5);
}

function parseTasksWithSolutionsText(text) {
    if (!text) return [];

    const rawBlocks = text
        .split(/(?:^|\n)(?=(?:\d+[\.\)]|№\s*\d+[\.\)]?)\s+)/)
        .map(b => b.trim())
        .filter(b => b.length >= 10);

    const parsedTasks = [];

    rawBlocks.forEach((block) => {
        let cleanBlock = block.replace(/^(?:\d+[\.\)]|№\s*\d+[\.\)]?)\s*/, '').trim();
        let question = cleanBlock;
        let solution = "Решение предоставлено автором задания.";
        let answer = "—";

        const solMatch = cleanBlock.match(/(?:Решение|Пояснение)\s*[:\-–—]?\s*([\s\S]*?)(?=(?:Ответ\s*[:\-–—]?)|$)/i);
        const ansMatch = cleanBlock.match(/Ответ\s*[:\-–—]?\s*([^\n\r]+)/i);

        if (solMatch) {
            solution = solMatch[1].trim();
            const qPart = cleanBlock.substring(0, solMatch.index).trim();
            if (qPart.length > 5) question = qPart;
        }

        if (ansMatch) {
            answer = ansMatch[1].trim();
            if (!solMatch) {
                const qPart = cleanBlock.substring(0, ansMatch.index).trim();
                if (qPart.length > 5) question = qPart;
            }
        }

        parsedTasks.push({
            TaskId: "ext-" + Math.random().toString(36).substring(2, 9),
            Question: question,
            Solution: solution,
            Answer: answer,
            Topic: "Пользовательские задания",
            TopicId: "general",
            Difficulty: "Средний",
            Grade: 9
        });
    });

    return parsedTasks;
}

async function submitCustomTasks() {
    const rawText = document.getElementById('custom-tasks-textarea').value.trim();
    if (!rawText) return alert("Вставьте текст заданий!");

    const student = students.find(s => s.id === currentStudentId);
    const grade = student ? student.grade : 9;
    const type = document.querySelector('input[name="custom-task-type"]:checked').value;

    document.getElementById('custom-tasks-modal').close();

    if (type === 'with-solution') {
        const parsed = parseTasksWithSolutionsText(rawText);
        if (parsed.length === 0) return alert("Не удалось выделить задания из текста.");

        if (currentMode !== 'generator') toggleView();

        rawGeneratedTasks = parsed;
        document.getElementById('response-container').style.display = 'block';
        renderGeneratedTasksView();
        acceptAndParseTasks();

        alert(`Загружено ${parsed.length} заданий с решениями.`);
        return;
    }

    const questions = splitRawQuestions(rawText);
    if (questions.length === 0) return alert("Не удалось выделить вопросы.");

    if (currentMode !== 'generator') toggleView();

    const btn = document.getElementById('generate-btn');
    const bgPanel = document.getElementById('bg-generation-panel');
    const bgStatusText = document.getElementById('bg-gen-status-text');
    const bgPct = document.getElementById('bg-gen-pct');
    const bgFill = document.getElementById('bg-gen-progress-fill');

    if (activeJobPollTimer) clearInterval(activeJobPollTimer);

    btn.disabled = true;
    bgPanel.style.display = "block";
    bgStatusText.innerText = `Отправка ${questions.length} заданий на решение...`;
    bgPct.innerText = "10%";
    bgFill.style.width = "10%";

    try {
        const data = await ApiService.startSolveCustomTasks({
            StudentId: currentStudentId || 0,
            StudentGrade: grade,
            Questions: questions
        });

        const targetJobId = data.jobId || data.JobId;
        if (!targetJobId) throw new Error("Сервер не вернул jobId для решения задач.");

        pollGenerationStatus(targetJobId);
    } catch (err) {
        console.error(err);
        btn.disabled = false;
        bgPanel.style.display = "none";
        alert("Ошибка отправки заданий на решение: " + err.message);
    }
}