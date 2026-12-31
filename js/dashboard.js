let allCurriculumTopics = [];
let rawGeneratedTasks = [];
let incomingGeneratedTasks = [];
let currentGenerationAudit = null;
let incomingGenerationAudit = null;
let students = [];
let currentStudentId = null;
let currentSubject = 'algebra';
let currentMode = 'home';
let currentDetailTopicId = null;
let currentDetailTopicTitle = '';
let showAllGrades = false;
let activeMistakeTasks = [];
let activeJobPollTimer = null;
let currentStudentReport = null;
let currentTopicSearchQuery = '';
let currentStudentSubTab = 'topics';
window.selectedTopicIds = new Set();
// Хранилище: topicId -> { easy: number, medium: number, hard: number }
window.selectedTopicMap = new Map();
window.switchGenerationResultTab = function (tab) {
    const tasks = document.getElementById('response-content');
    const audit = document.getElementById('generation-audit-content');
    const tasksButton = document.getElementById('btn-generation-tasks');
    const auditButton = document.getElementById('btn-generation-audit');
    if (!tasks || !audit) {
        console.warn('Generation result tabs are unavailable in the current view.');
        return;
    }
    const showAudit = tab === 'audit';
    tasks.style.display = showAudit ? 'none' : 'block';
    audit.style.display = showAudit ? 'block' : 'none';
    if (tasksButton) tasksButton.className = showAudit ? 'tab-btn' : 'tab-btn active';
    if (auditButton) auditButton.className = showAudit ? 'tab-btn active' : 'tab-btn';
    if (showAudit) renderGenerationAudit(currentGenerationAudit);
};

function renderGenerationAudit(auditData) {
    const container = document.getElementById('generation-audit-content');
    if (!container) return;
    const audit = auditData || currentGenerationAudit;
    if (!audit) {
        container.innerHTML = '<div style="color:var(--text-muted);">Для этой генерации подробный маршрут ещё не записывался.</div>';
        return;
    }
    const requested = audit.RequestedCount ?? audit.requestedCount ?? 0;
    const generated = audit.GeneratedCount ?? audit.generatedCount ?? 0;
    const entries = audit.Entries || audit.entries || [];
    const bankNote = audit.BankUsageSummary || audit.bankUsageSummary || '';
    const failed = entries.filter(x => !(x.IsSuccessful ?? x.isSuccessful));
    let html = '<div style="display:flex;gap:10px;flex-wrap:wrap;margin-bottom:14px;">' +
        '<div style="background:#eff6ff;border:1px solid #bfdbfe;border-radius:10px;padding:12px 16px;"><div style="font-size:11px;color:#475569;">Запрошено</div><b style="font-size:22px;">' + requested + '</b></div>' +
        '<div style="background:#ecfdf5;border:1px solid #a7f3d0;border-radius:10px;padding:12px 16px;"><div style="font-size:11px;color:#475569;">Сформировано</div><b style="font-size:22px;">' + generated + '</b></div>' +
        '<div style="background:#fff7ed;border:1px solid #fed7aa;border-radius:10px;padding:12px 16px;"><div style="font-size:11px;color:#475569;">Не сформировано</div><b style="font-size:22px;">' + failed.reduce((sum, x) => sum + (x.Count ?? x.count ?? 1), 0) + '</b></div></div>';
    if (bankNote) html += '<div style="padding:12px 14px;background:#f8fafc;border:1px solid var(--border);border-radius:9px;margin-bottom:16px;line-height:1.55;"><b>Как использовался банк заданий</b><div style="margin-top:4px;">' + escapeHtml(bankNote) + '</div></div>';
    if (!entries.length) html += '<div style="color:var(--text-muted);">Подробных записей о задачах нет.</div>';
    else {
        html += '<div style="display:flex;flex-direction:column;gap:10px;">';
        entries.forEach((entry, index) => {
            const ok = entry.IsSuccessful ?? entry.isSuccessful;
            const count = entry.Count ?? entry.count ?? 1;
            const title = entry.OutcomeTitle || entry.outcomeTitle || (ok ? 'Задание сформировано' : 'Не сформировано');
            const topic = entry.Topic || entry.topic || 'Тема не определена';
            const difficulty = entry.Difficulty || entry.difficulty || '';
            const details = entry.Details || entry.details || 'Причина не записана.';
            const taskId = entry.TaskId || entry.taskId || '';
            const background = ok ? '#f8fafc' : '#fff7ed';
            const border = ok ? '#e2e8f0' : '#fdba74';
            html += '<article style="padding:13px 15px;border:1px solid ' + border + ';border-radius:10px;background:' + background + ';">' +
                '<div style="display:flex;gap:8px;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;"><b>' +
                (ok ? '№' + (index + 1) + ' · ' : '') + escapeHtml(title) + '</b><span style="font-size:11px;font-weight:700;color:' +
                (ok ? '#166534' : '#9a3412') + ';">' + (ok ? 'СФОРМИРОВАНО' : 'НЕУДАЧА · ' + count + ' шт.') + '</span></div>' +
                '<div style="font-size:12px;color:var(--text-muted);margin:5px 0 8px;">' + escapeHtml(topic) +
                (difficulty ? ' · ' + escapeHtml(difficulty) : '') + (taskId ? ' · ID: ' + escapeHtml(taskId) : '') + '</div>' +
                '<div style="font-size:13px;line-height:1.6;white-space:pre-wrap;">' + escapeHtml(details) + '</div></article>';
        });
        html += '</div>';
    }
    container.innerHTML = html;
}

function mergeGenerationAudits(first, second) {
    if (!first) return second || null;
    if (!second) return first;
    return {
        RequestedCount: (first.RequestedCount ?? first.requestedCount ?? 0) + (second.RequestedCount ?? second.requestedCount ?? 0),
        GeneratedCount: (first.GeneratedCount ?? first.generatedCount ?? 0) + (second.GeneratedCount ?? second.generatedCount ?? 0),
        BankUsageSummary: [first.BankUsageSummary || first.bankUsageSummary, second.BankUsageSummary || second.bankUsageSummary].filter(Boolean).join('\n\n'),
        Entries: (first.Entries || first.entries || []).concat(second.Entries || second.entries || [])
    };
}


// Нормализация тем с бэкенда для защиты от любого регистра (PascalCase / camelCase)
function setCurriculumTopics(rawTopics) {
    if (!rawTopics || !Array.isArray(rawTopics)) {
        allCurriculumTopics = [];
        return;
    }
    allCurriculumTopics = rawTopics.map(t => ({
        id: t.id || t.Id || '',
        grade: parseInt(t.grade || t.Grade) || 7,
        subject: (t.subject || t.Subject || 'algebra').toLowerCase(),
        name: t.name || t.Name || '',
        synonyms: (t.synonyms || t.Synonyms || []).map(s => String(s).toLowerCase()),
        prerequisites: t.prerequisites || t.Prerequisites || []
    }));
}

async function testAiProviders() {
    const panel = document.getElementById('ai-provider-test-panel');
    const summary = document.getElementById('ai-provider-test-summary');
    const results = document.getElementById('ai-provider-test-results');
    const button = document.getElementById('btn-test-ai-providers');
    if (!panel || !summary || !results || !button) return;

    panel.style.display = 'block';
    summary.textContent = 'Проверяем модели по очереди. Это может занять до минуты...';
    results.innerHTML = '';
    button.disabled = true;
    button.textContent = '⏳ Проверка...';

    try {
        const report = await ApiService.testAiProviders();
        if (report.Error) throw new Error(report.Error);
        const counts = report.ProviderKeyCounts || {};
        const countLine = Object.entries(counts)
            .map(([provider, count]) => escapeHtml(provider) + ': ' + (Number(count) || 0) + '/5 сохранено')
            .join(' · ');
        const working = (report.VerifiedWorkingModels || []).length;
        const total = Object.keys(report.TestReport || {}).length;
        summary.innerHTML = '<div><b>Работающие модельные слоты:</b> ' + working + ' из ' + total + '</div>' +
            '<div style="margin-top:5px;">' + (countLine || 'Количество сохранённых ключей не получено.') + '</div>';

        const providerNames = {
            openrouter: 'OpenRouter',
            zai: 'Z.AI',
            cloudflare: 'Cloudflare Workers AI'
        };
        results.innerHTML = Object.entries(report.TestReport || {}).map(([model, status]) => {
            const parts = model.split('::');
            const provider = providerNames[(parts[0] || '').toLowerCase()] || 'Неизвестный провайдер';
            const modelName = parts.slice(1).join('::') || model;
            const ok = String(status).includes('OK');
            return '<div style="border:1px solid var(--border); border-radius:8px; padding:9px 11px; display:flex; flex-wrap:wrap; justify-content:space-between; gap:8px;">' +
                '<div><b>' + escapeHtml(provider) + '</b><div style="font-size:12px; color:var(--text-muted);">' + escapeHtml(modelName) + '</div></div>' +
                '<div style="font-size:12px; font-weight:700; color:' + (ok ? '#15803d' : '#b91c1c') + ';">' + escapeHtml(status) + '</div></div>';
        }).join('') || '<div>Сервер не вернул результатов проверки.</div>';
    } catch (error) {
        summary.textContent = 'Проверка не выполнена: ' + (error.message || error);
        results.innerHTML = '';
    } finally {
        button.disabled = false;
        button.textContent = '🧪 Проверить AI-провайдеры';
    }
}

window.onload = async () => {
    if (!ApiService.getToken()) {
        showLoginDialog();
        return;
    }

    await loadInitialData();
    openHomePage();

    // Восстановление активного процесса генерации при случайном F5
    const pendingJobId = sessionStorage.getItem('active_generation_job_id');
    if (pendingJobId) {
        toggleView();
        const bgPanel = document.getElementById('bg-generation-panel');
        if (bgPanel) bgPanel.style.display = 'block';
        pollGenerationStatus(pendingJobId);
    }
};

async function loadInitialData() {
    try {
        const [loadedStudents, loadedTopics] = await Promise.all([
            ApiService.getStudents(),
            ApiService.getTopics()
        ]);
        students = loadedStudents || [];
        setCurriculumTopics(loadedTopics);
    } catch (e) {
        console.error("Ошибка первичной загрузки данных:", e);
    }
}

async function ensureTopicsLoaded() {
    if (!allCurriculumTopics || allCurriculumTopics.length === 0) {
        try {
            const loaded = await ApiService.getTopics();
            setCurriculumTopics(loaded);
        } catch (e) {
            console.error("Не удалось подгрузить темы:", e);
        }
    }
}

function showLoginDialog() {
    const modal = document.getElementById('login-modal');
    if (modal && !modal.open) {
        document.getElementById('login-password-input').value = '';
        document.getElementById('login-error-msg').style.display = 'none';
        modal.showModal();
    }
}

async function submitLogin() {
    const pass = document.getElementById('login-password-input').value.trim();
    if (!pass) return;

    const ok = await ApiService.login(pass);
    if (ok) {
        document.getElementById('login-modal').close();
        await loadInitialData();
        openHomePage();
    } else {
        document.getElementById('login-error-msg').style.display = 'block';
    }
}

function escapeHtml(text) {
    if (!text) return "";
    return String(text)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}

function escapeHtmlWithLineBreaks(text) {
    return escapeHtml(text || '')
        .replace(/\r\n/g, '<br>')
        .replace(/\n/g, '<br>')
        .replace(/\r/g, '<br>');
}

function calculateStudentAverageMetric(student) {
    if (!student.metrics) {
        return { avg: 0, rawAvg: 0, readiness: 0, topicCount: 0, totalTasks: 0, coveragePct: 0, disabledCount: 0 };
    }

    const disabled = student.disabledTopics || [];
    let totalBayesianPct = 0;
    let totalRawPct = 0;
    let topicCount = 0;
    let totalTasks = 0;

    const PRIOR_MEAN = 0.50;
    const PSEUDO_COUNT = 3.0;

    for (const [topicKey, data] of Object.entries(student.metrics)) {
        if (disabled.includes(topicKey)) continue;
        if (data && data.total > 0) {
            const rawPct = Math.min(100, (data.score / data.total) * 100);
            const bayesianPct = Math.min(100, ((data.score + (PSEUDO_COUNT * PRIOR_MEAN)) / (data.total + PSEUDO_COUNT)) * 100);

            totalRawPct += rawPct;
            totalBayesianPct += bayesianPct;
            topicCount++;
            totalTasks += data.total;
        }
    }

    const studentGrade = student.grade || 9;
    const curriculumForGrade = (allCurriculumTopics && allCurriculumTopics.length > 0)
        ? allCurriculumTopics.filter(t => t.grade <= studentGrade)
        : [];

    const activeCurriculumCount = Math.max(1, (curriculumForGrade.length || 20) - disabled.length);

    const avg = topicCount > 0 ? Math.round(totalBayesianPct / topicCount) : 0;
    const rawAvg = topicCount > 0 ? Math.round(totalRawPct / topicCount) : 0;
    const coveragePct = Math.min(100, Math.round((topicCount / activeCurriculumCount) * 100));
    const readiness = Math.round((avg * (coveragePct / 100)));

    return { avg, rawAvg, readiness, topicCount, totalTasks, coveragePct, disabledCount: disabled.length };
}

function openHomePage() {
    currentMode = 'home';
    currentStudentId = null;
    currentStudentReport = null;
    currentTopicSearchQuery = '';
    clearSelectedTopics();

    document.getElementById('panel-title').innerText = "Все ученики";
    document.getElementById('panel-desc').innerText = "Сводка успеваемости и средние метрики";
    document.getElementById('btn-edit-student').style.display = 'none';
    document.getElementById('btn-back-home').style.display = 'none';
    document.getElementById('btn-mistakes-open').style.display = 'none';
    document.getElementById('btn-toggle-view').style.display = 'none';

    const scoreBadge = document.getElementById('panel-score-badge');
    if (scoreBadge) scoreBadge.style.display = 'none';

    document.getElementById('btn-sidebar-home').className = 'nav-home-btn active';
    document.getElementById('btn-open-hw').style.display = 'none';
    document.getElementById('btn-add-custom-tasks').style.display = 'none';

    renderStudentsList();
    renderHomePage();
    updateViewVisibility();
}

function renderHomePage() {
    const grid = document.getElementById('students-home-grid');
    grid.innerHTML = '';

    if (!students || students.length === 0) {
        grid.innerHTML = `
            <div style="grid-column: 1 / -1; text-align: center; padding: 50px; color: var(--text-muted); background: #f8fafc; border-radius: 12px; border: 1px dashed var(--border);">
                Учеников пока нет. Нажмите <b>«+ Добавить»</b> в боковом меню, чтобы создать первого ученика.
            </div>
        `;
        return;
    }

    students.forEach(s => {
        const readiness = s.curriculumReadiness !== undefined ? Math.round(s.curriculumReadiness) : 0;
        const mastery = s.activeMastery !== undefined ? Math.round(s.activeMastery) : 0;
        const coveragePct = s.coverageRatio !== undefined ? Math.round(s.coverageRatio * 100) : 0;
        const totalSolved = s.solvedCount !== undefined ? s.solvedCount : (s.totalAttempted || 0);

        const disabledCount = (s.disabledTopics || []).length;
        const activeTopicsCount = Object.entries(s.metrics || {})
            .filter(([k, v]) => !(s.disabledTopics || []).includes(k) && v && v.total > 0).length;

        let color = '#94a3b8', badgeBg = '#f1f5f9', badgeText = '#64748b';

        if (activeTopicsCount > 0) {
            if (readiness < 40) { color = 'var(--danger)'; badgeBg = '#fee2e2'; badgeText = '#b91c1c'; }
            else if (readiness < 70) { color = 'var(--warning)'; badgeBg = '#fef3c7'; badgeText = '#b45309'; }
            else { color = 'var(--success)'; badgeBg = '#dcfce7'; badgeText = '#15803d'; }
        }

        const disabledBadgeHtml = disabledCount > 0
            ? `<span style="font-size: 10px; background: #fff1f2; color: #e11d48; padding: 2px 6px; border-radius: 4px; font-weight: 600;">Отключено тем: ${disabledCount}</span>`
            : '';

        const card = document.createElement('div');
        card.className = 'student-home-card';
        card.onclick = () => selectStudent(s.id);

        card.innerHTML = `
            <div>
                <div class="home-card-header">
                    <div>
                        <div class="home-card-name">${escapeHtml(s.name)}</div>
                        <div class="home-card-grade">${s.grade} класс</div>
                    </div>
                    <div style="text-align: right;">
                        <div class="home-card-badge" style="background: ${badgeBg}; color: ${badgeText};">
                            ${activeTopicsCount > 0 ? readiness + '%' : '—'}
                        </div>
                        <span style="font-size: 10px; color: var(--text-muted); display: block; margin-top: 2px;">готовность</span>
                    </div>
                </div>
                <div class="home-card-desc">${escapeHtml(s.desc || 'Без описания')}</div>
                <div style="margin-bottom: 10px;">${disabledBadgeHtml}</div>
            </div>

            <div>
                <div style="display: flex; justify-content: space-between; font-size: 11px; font-weight: 600; margin-bottom: 5px; color: var(--text-main);">
                    <span>Мастерство: <b>${activeTopicsCount > 0 ? mastery + '%' : '—'}</b></span>
                    <span>Охват: <b>${coveragePct}%</b></span>
                </div>
                <div class="home-card-progress-bar">
                    <div class="home-card-progress-fill" style="width: ${activeTopicsCount > 0 ? readiness : 0}%; background: ${color};"></div>
                </div>
                <div class="home-card-footer">
                    <span>Пройдено тем: <b>${activeTopicsCount}</b></span>
                    <span>Решено верно: <b>${totalSolved}</b></span>
                </div>
            </div>
        `;
        grid.appendChild(card);
    });
}

function renderStudentsList() {
    const list = document.getElementById('students-list');
    list.innerHTML = '';
    students.forEach(s => {
        const readiness = s.curriculumReadiness !== undefined ? Math.round(s.curriculumReadiness) : 0;
        const totalSolved = s.solvedCount !== undefined ? s.solvedCount : (s.totalAttempted || 0);

        const div = document.createElement('div');
        div.className = `student-item ${s.id === currentStudentId ? 'active' : ''}`;
        div.onclick = () => selectStudent(s.id);
        div.innerHTML = `
            <div style="display: flex; justify-content: space-between; align-items: center;">
                <span class="student-name">${escapeHtml(s.name)}</span>
                <span style="font-size: 11px; font-weight: 700; opacity: 0.85;">${totalSolved > 0 ? readiness + '%' : ''}</span>
            </div>
            <div class="student-desc">${s.grade} класс • ${escapeHtml(s.desc)}</div>
        `;
        list.appendChild(div);
    });
}

async function selectStudent(id) {
    currentStudentId = id;
    clearSelectedTopics();
    currentTopicSearchQuery = '';

    const student = students.find(s => s.id === id);
    if (!student) return;

    // --- АВТОМИГРАЦИЯ: Перенос логарифмов из временного ID в официальную тему каталога ---
    if (student.metrics && student.metrics['alg-10-log-eq']) {
        await ensureTopicsLoaded();
        const officialLogTopic = allCurriculumTopics.find(t =>
            t.name.toLowerCase().includes('логарифм') ||
            (t.synonyms && t.synonyms.some(s => s.includes('логарифм')))
        );

        if (officialLogTopic && officialLogTopic.id !== 'alg-10-log-eq') {
            const targetId = officialLogTopic.id;
            const orphan = student.metrics['alg-10-log-eq'];

            if (!student.metrics[targetId]) {
                student.metrics[targetId] = orphan;
            } else {
                student.metrics[targetId].total += orphan.total;
                student.metrics[targetId].score += orphan.score;
                student.metrics[targetId].tasks = (student.metrics[targetId].tasks || []).concat(orphan.tasks || []);
            }

            delete student.metrics['alg-10-log-eq'];

            // Сохраняем объединенные метрики в базу данных
            ApiService.updateStudent(student).catch(e => console.error("Ошибка миграции метрик:", e));
        }
    }
    // ------------------------------------------------------------------------------------

    await ensureTopicsLoaded();

    document.getElementById('btn-sidebar-home').className = 'nav-home-btn';
    document.getElementById('panel-title').innerText = student.name;
    document.getElementById('panel-desc').innerText = `${student.grade} класс • ${student.desc}`;

    ApiService.getStudentAssessment(id).then(report => {
        if (report && currentStudentId === id) {
            currentStudentReport = report;

            document.getElementById('panel-desc').innerText =
                `${student.grade} класс • ${student.desc} | Готовность: ${report.CurriculumReadiness || report.curriculumReadiness}% (Мастерство: ${report.ActiveMastery || report.activeMastery}%, Охват: ${Math.round((report.CoverageRatio || report.coverageRatio || 0) * 100)}%)`;

            const scoreBadge = document.getElementById('panel-score-badge');
            const scoreVal = document.getElementById('panel-score-value');
            const scoreRange = document.getElementById('panel-score-range');

            const score = report.EstimatedTestScore ?? report.estimatedTestScore;
            const min = report.ScoreRangeMin ?? report.scoreRangeMin;
            const max = report.ScoreRangeMax ?? report.scoreRangeMax;

            if (scoreBadge && score !== undefined && score > 0) {
                scoreVal.innerText = `${score} б.`;
                scoreRange.innerText = `вилка: ${min}–${max}`;
                scoreBadge.style.display = 'block';
            } else if (scoreBadge) {
                scoreBadge.style.display = 'none';
            }

            const gapsBanner = document.getElementById('foundational-gaps-banner');
            const gapsList = document.getElementById('foundational-gaps-list');
            const gaps = report.FoundationalGaps || report.foundationalGaps || [];

            if (gapsBanner && gapsList) {
                if (gaps.length > 0) {
                    gapsList.innerHTML = gaps.map(g => {
                        const rootId = g.RootTopicId || g.rootTopicId || '';
                        const rootName = (g.RootTopicName || g.rootTopicName || '').replace(/'/g, "\\'");
                        const blockedName = escapeHtml(g.BlockedTopicName || g.blockedTopicName);
                        const mastery = g.RootMastery ? (g.RootMastery || g.rootMastery) + '%' : 'не начата';

                        return `• Трудности в теме <b>«${blockedName}»</b> вызваны слабым фундаментом в теме <a href="javascript:void(0)" style="color: var(--primary); font-weight: 700; text-decoration: underline;" onclick="openMetricDetail('${rootId}', '${rootName}')">«${escapeHtml(g.RootTopicName || g.rootTopicName)}»</a> (${mastery}).`;
                    }).join('<br>');
                    gapsBanner.style.display = 'block';
                } else {
                    gapsBanner.style.display = 'none';
                }
            }

            renderTopicsGridOnly();
        }
    });

    document.getElementById('btn-edit-student').style.display = 'inline-flex';
    document.getElementById('btn-back-home').style.display = 'inline-block';
    document.getElementById('btn-mistakes-open').style.display = 'inline-flex';

    const btnHw = document.getElementById('btn-open-hw');
    const badgeHw = document.getElementById('hw-badge');
    const hwCount = (student.activeHomework || []).length;

    btnHw.style.display = 'inline-flex';
    if (hwCount > 0) {
        badgeHw.innerText = hwCount;
        badgeHw.style.display = 'inline-block';
    } else {
        badgeHw.style.display = 'none';
    }

    document.getElementById('btn-toggle-view').style.display = 'inline-block';
    document.getElementById('btn-toggle-view').innerText = 'Сгенерировать задания';
    document.getElementById('btn-toggle-view').className = 'btn-primary';
    document.getElementById('btn-add-custom-tasks').style.display = 'inline-flex';

    const notesCard = document.getElementById('student-notes-card');
    const notesText = document.getElementById('student-notes-text');
    if (student.notes && student.notes.trim()) {
        notesText.innerText = student.notes;
        notesCard.style.display = 'flex';
    } else {
        notesCard.style.display = 'none';
    }

    renderSubjectTabs(student.grade);

    currentMode = 'dashboard';
    currentStudentSubTab = 'topics';
    updateStudentSubTabsUI();
    updateViewVisibility();
    renderStudentsList();
    renderMetricsDashboardStructure();
}

function renderSubjectTabs(grade) {
    const tabsContainer = document.getElementById('subject-tabs-container');
    if (!tabsContainer) return;

    if (grade <= 6) {
        currentSubject = 'math';
        tabsContainer.innerHTML = `
            <div class="tab-btn active" style="width: 100%; cursor: default;">
                📘 Математика (5–6 класс)
            </div>
        `;
    } else {
        if (currentSubject === 'math') currentSubject = 'algebra';
        tabsContainer.innerHTML = `
            <div class="tab-btn ${currentSubject === 'algebra' ? 'active' : ''}" onclick="switchSubject('algebra')" id="tab-algebra">
                Алгебра и арифметика (5–11 класс)
            </div>
            <div class="tab-btn ${currentSubject === 'geometry' ? 'active' : ''}" onclick="switchSubject('geometry')" id="tab-geometry">
                Геометрия (5–11 класс)
            </div>
        `;
    }
}

function switchSubject(subject) {
    currentSubject = subject;
    const tabAlg = document.getElementById('tab-algebra');
    const tabGeom = document.getElementById('tab-geometry');
    if (tabAlg) tabAlg.className = `tab-btn ${subject === 'algebra' ? 'active' : ''}`;
    if (tabGeom) tabGeom.className = `tab-btn ${subject === 'geometry' ? 'active' : ''}`;
    renderTopicsGridOnly();
}

function toggleGradeFilter() {
    showAllGrades = !showAllGrades;
    renderTopicsGridOnly();
}

// Создаем постоянную панель фильтров (инпут создается 1 раз и НЕ уничтожается при вводе)
function renderMetricsDashboardStructure() {
    const container = document.getElementById('metrics-container');
    if (!container) return;
    container.innerHTML = '';

    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    const filterBar = document.createElement('div');
    filterBar.className = 'dashboard-filter-bar';
    filterBar.innerHTML = `
        <div style="display: flex; align-items: center; gap: 14px;">
            <span style="font-size: 13px; font-weight: 600;">Текущий уровень: <b>${student.grade} класс</b></span>
            <label style="font-size: 13px; cursor: pointer; display: flex; align-items: center; gap: 6px; margin: 0; user-select: none;">
                <input type="checkbox" id="chk-show-all" ${showAllGrades ? 'checked' : ''} onchange="toggleGradeFilter()">
                Показывать старшие классы
            </label>
        </div>
        <div class="search-box-wrapper">
            <input type="text" 
                   id="topic-search-input" 
                   class="topic-search-input" 
                   placeholder="🔍 Поиск темы или формулы..." 
                   autocomplete="off"
                   oninput="handleTopicSearch(this.value)">
            <button type="button" id="btn-search-clear" class="btn-search-clear" style="display: none;" onclick="clearTopicSearch()">✕</button>
        </div>
    `;
    container.appendChild(filterBar);

    const topicsBody = document.createElement('div');
    topicsBody.id = 'metrics-topics-body';
    container.appendChild(topicsBody);

    renderTopicsGridOnly();
}

// Отрисовка тем (обновляет только контейнер карточек, не пересоздавая поле поиска)
function renderTopicsGridOnly() {
    const container = document.getElementById('metrics-topics-body');
    if (!container) return;
    container.innerHTML = '';

    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    if (!student.disabledTopics) student.disabledTopics = [];
    const disabled = student.disabledTopics || [];

    const isSearchActive = !!currentTopicSearchQuery.trim();
    const query = currentTopicSearchQuery.trim().toLowerCase();

    let displayTopics = [];

    if (isSearchActive) {
        // СКВОЗНОЙ ПОИСК ПО ВСЕМ ПРЕДМЕТАМ, НАЗВАНИЯМ И СИНОНИМАМ ФОРМУЛ
        displayTopics = allCurriculumTopics.filter(t => {
            const name = t.name.toLowerCase();
            const id = t.id.toLowerCase();
            const synMatch = t.synonyms && t.synonyms.some(s => s.includes(query));
            return name.includes(query) || id.includes(query) || synMatch;
        });

        if (displayTopics.length === 0) {
            container.innerHTML = `
                <div style="text-align: center; padding: 40px 20px; background: #f8fafc; border-radius: 8px; border: 1px dashed var(--border); color: var(--text-muted);">
                    По запросу «<b>${escapeHtml(currentTopicSearchQuery)}</b>» тем не найдено.
                    <div style="margin-top: 8px;">
                        <button type="button" class="btn-secondary" style="font-size: 12px; padding: 4px 10px;" onclick="clearTopicSearch()">Сбросить поиск</button>
                    </div>
                </div>
            `;
            return;
        }
    } else {
        // РЕЖИМ ВКЛАДКИ (алгебра / геометрия / математика)
        displayTopics = allCurriculumTopics.filter(t => {
            if (currentSubject === 'algebra') {
                // В алгебру включаем алгебру 7-11 классов и всю арифметику/алгебру 5-6 классов
                return t.subject === 'algebra' ||
                    (t.subject === 'math' && t.id !== 'math-05-geometry-basic' && t.id !== 'math-06-circle-geometry');
            }
            if (currentSubject === 'geometry') {
                // В геометрию включаем геометрию 7-11 классов и наглядную геометрию 5-6 классов
                return t.subject === 'geometry' ||
                    t.id === 'math-05-geometry-basic' ||
                    t.id === 'math-06-circle-geometry';
            }
            return t.subject === currentSubject;
        });
    }

    // Запоминаем, какие классы были открыты преподавателем вручную
    const openGrades = new Set();
    container.querySelectorAll('details.grade-accordion').forEach(d => {
        if (d.open && d.dataset.grade) {
            openGrades.add(parseInt(d.dataset.grade));
        }
    });

    // Группировка по классам
    const byGrade = {};
    displayTopics.forEach(t => {
        if (!byGrade[t.grade]) byGrade[t.grade] = [];
        byGrade[t.grade].push(t);
    });

    Object.keys(byGrade).map(Number).sort((a, b) => a - b).forEach(gradeNum => {
        if (!isSearchActive && !showAllGrades && gradeNum > student.grade) return;

        const topics = byGrade[gradeNum];
        const details = document.createElement('details');
        details.className = 'grade-accordion';
        details.dataset.grade = gradeNum;
        // Раздел остается открытым, если его открыл преподаватель, либо это текущий класс
        details.open = isSearchActive || openGrades.has(gradeNum) || (gradeNum <= student.grade);

        let gradeHtml = `
            <summary class="grade-summary">
                <span><b>${gradeNum} класс</b> ${gradeNum > student.grade ? '<span style="color:var(--warning); font-size:12px; margin-left:8px;">(Опережение программы)</span>' : ''}</span>
                <span style="font-size: 12px; color: var(--text-muted);">тем: ${topics.length} ▼</span>
            </summary>
            <div class="topics-grid">`;

        topics.forEach(meta => {
            const isDisabled = disabled.includes(meta.id) || disabled.includes(meta.name);
            const isTopicSelected = selectedTopicIds.has(meta.id);

            const m = (student.metrics && (student.metrics[meta.id] || student.metrics[meta.name])) || null;

            let pct = 0, text = "Не начато", color = "#cbd5e1";
            if (m && m.total > 0) {
                // Если серверная аналитика загружена — берем точный Байесовский процент
                const topicStat = (currentStudentReport?.Topics || currentStudentReport?.topics || [])
                    .find(s => (s.TopicId || s.topicId) === meta.id);

                pct = (topicStat && topicStat.TotalTasks > 0)
                    ? (topicStat.BayesianPercentage ?? topicStat.bayesianPercentage ?? Math.min(100, (m.score / m.total) * 100))
                    : Math.min(100, (m.score / m.total) * 100);

                text = `${m.score.toFixed(1)} / ${m.total} решено`;
                if (pct < 50) color = 'var(--danger)';
                else if (pct < 80) color = 'var(--warning)';
                else color = 'var(--success)';
            }
            const displayPct = Number.isInteger(pct) ? pct : pct.toFixed(1);

            const topicStat = (currentStudentReport?.Topics || currentStudentReport?.topics || [])
                .find(s => (s.TopicId || s.topicId) === meta.id);

            const needsReview = topicStat ? (topicStat.NeedsReview || topicStat.needsReview) : false;
            const daysAgo = topicStat ? (topicStat.DaysSinceLastPractice ?? topicStat.daysSinceLastPractice) : null;

            const reviewBadgeHtml = needsReview
                ? `<span style="font-size: 10px; background: #fef3c7; color: #b45309; padding: 2px 6px; border-radius: 4px; font-weight: 700; margin-left: 6px;" title="Не повторялась ${daysAgo} дн.">⏳ Повторить</span>`
                : '';

            // Бейдж предмета при сквозном поиске
            let subjectBadge = '';
            if (isSearchActive) {
                if (meta.subject === 'geometry') subjectBadge = `<span class="search-subject-badge badge-sub-geometry">Геом</span>`;
                else if (meta.subject === 'algebra') subjectBadge = `<span class="search-subject-badge badge-sub-algebra">Алг</span>`;
                else subjectBadge = `<span class="search-subject-badge badge-sub-math">Мат</span>`;
            }

            gradeHtml += `
    <div class="topic-card ${isDisabled ? 'disabled-topic' : ''} ${window.selectedTopicMap.has(meta.id) ? 'selected-for-lesson' : ''}"
         data-topic-id="${meta.id}"
         onclick="${!isDisabled ? `openMetricDetail('${meta.id}', '${meta.name.replace(/'/g, "\\'")}')` : ''}"
         title="${isDisabled ? 'Метрика выключена' : 'Кликните для просмотра заданий'}">
        <div class="topic-header" style="display: flex; justify-content: space-between; align-items: flex-start; gap: 8px;">
            <div style="display: flex; align-items: flex-start; gap: 8px; flex: 1;">
                <input type="checkbox" class="topic-select-checkbox" title="Выбрать тему в урок"
                       ${window.selectedTopicMap.has(meta.id) ? 'checked' : ''}${isDisabled ? 'disabled' : ''}
                       onclick="event.stopPropagation();"
                       onchange="toggleTopicSelection('${meta.id}')">
                <span class="topic-title">
                    ${subjectBadge}${escapeHtml(meta.name)}${reviewBadgeHtml}
                </span>
            </div>
                        <input type="checkbox" class="topic-toggle"
                               title="${isDisabled ? 'Включить тему' : 'Отключить тему'}"
                               ${!isDisabled ? 'checked' : ''}
                               onclick="event.stopPropagation();"
                               onchange="toggleTopicActive('${meta.id}')">
                    </div>
                    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 6px;">
                        <span style="font-size: 11px; color: #64748b;">${isDisabled ? 'Тема отключена' : text}</span>
                        <span class="topic-pct" style="color: ${pct > 0 && !isDisabled ? color : '#94a3b8'}">
                            ${pct > 0 && !isDisabled ? displayPct + '%' : '-'}
                        </span>
                    </div>
                    <div class="progress-bar-bg">
                        <div class="progress-bar-fill" style="width: ${isDisabled ? 0 : pct}%; background: ${color}"></div>
                    </div>
                </div>
            `;
        });

        gradeHtml += `</div>`;
        details.innerHTML = gradeHtml;
        container.appendChild(details);
    });

    // Отрисовка заданий, не привязанных к официальному каталогу программы (например, добавленные вручную)
    if (!isSearchActive && student.metrics) {
        const catalogIds = new Set(allCurriculumTopics.map(t => t.id.toLowerCase()));
        const extraTopicKeys = Object.keys(student.metrics).filter(k =>
            !catalogIds.has(k.toLowerCase()) &&
            student.metrics[k] &&
            student.metrics[k].total > 0
        );

        if (extraTopicKeys.length > 0) {
            const extraDetails = document.createElement('details');
            extraDetails.className = 'grade-accordion';
            extraDetails.open = true;

            let extraHtml = `
                <summary class="grade-summary" style="background: #f1f5f9;">
                    <span><b>📌 Дополнительные и свои задания</b></span>
                    <span style="font-size: 12px; color: var(--text-muted);">тем: ${extraTopicKeys.length} ▼</span>
                </summary>
                <div class="topics-grid">`;

            extraTopicKeys.forEach(key => {
                const m = student.metrics[key];
                const pct = m.total > 0 ? Math.min(100, (m.score / m.total) * 100) : 0;
                const displayPct = Number.isInteger(pct) ? pct : pct.toFixed(1);
                let color = 'var(--success)';
                if (pct < 50) color = 'var(--danger)';
                else if (pct < 80) color = 'var(--warning)';

                extraHtml += `
                    <div class="topic-card" onclick="openMetricDetail('${key}', 'Дополнительные задания (${key})')">
                        <div class="topic-header">
                            <span class="topic-title">Пользовательские задания (${escapeHtml(key)})</span>
                        </div>
                        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 6px;">
                            <span style="font-size: 11px; color: #64748b;">${m.score.toFixed(1)} / ${m.total} решено</span>
                            <span class="topic-pct" style="color: ${color}">${displayPct}%</span>
                        </div>
                        <div class="progress-bar-bg">
                            <div class="progress-bar-fill" style="width: ${pct}%; background: ${color}"></div>
                        </div>
                    </div>
                `;
            });

            extraHtml += `</div>`;
            extraDetails.innerHTML = extraHtml;
            container.appendChild(extraDetails);
        }
    }
}

function handleTopicSearch(val) {
    currentTopicSearchQuery = val;
    const btnClear = document.getElementById('btn-search-clear');
    if (btnClear) btnClear.style.display = val.trim() ? 'block' : 'none';
    renderTopicsGridOnly();
}

function clearTopicSearch() {
    currentTopicSearchQuery = '';
    const input = document.getElementById('topic-search-input');
    const btnClear = document.getElementById('btn-search-clear');
    if (input) {
        input.value = '';
        input.focus();
    }
    if (btnClear) btnClear.style.display = 'none';
    renderTopicsGridOnly();
}

// Глобальное хранилище: TopicId -> Количество задач
if (!window.selectedTopicMap) window.selectedTopicMap = new Map();
if (!window.selectedTopicIds) window.selectedTopicIds = new Set();

function toggleTopicSelection(topicId) {
    if (!topicId) return;

    if (window.selectedTopicMap.has(topicId)) {
        window.selectedTopicMap.delete(topicId);
        window.selectedTopicIds.delete(topicId);
    } else {
        // По умолчанию для новой темы ставим: 2 легких, 3 средних, 1 сложная (всего 6)
        window.selectedTopicMap.set(topicId, { easy: 2, medium: 3, hard: 1 });
        window.selectedTopicIds.add(topicId);
    }

    const card = document.querySelector(`.topic-card[data-topic-id="${topicId}"]`);
    if (card) {
        const isSel = window.selectedTopicMap.has(topicId);
        card.classList.toggle('selected-for-lesson', isSel);
        const chk = card.querySelector('.topic-select-checkbox');
        if (chk) chk.checked = isSel;
    }

    updateQuickDockUI();
}

function removeSelectedTopic(topicId) {
    window.selectedTopicMap.delete(topicId);
    window.selectedTopicIds.delete(topicId);

    const card = document.querySelector(`.topic-card[data-topic-id="${topicId}"]`);
    if (card) {
        card.classList.remove('selected-for-lesson');
        const chk = card.querySelector('.topic-select-checkbox');
        if (chk) chk.checked = false;
    }

    updateQuickDockUI();
}

function clearSelectedTopics() {
    window.selectedTopicMap.clear();
    window.selectedTopicIds.clear();

    document.querySelectorAll('.topic-card.selected-for-lesson').forEach(c => {
        c.classList.remove('selected-for-lesson');
        const chk = c.querySelector('.topic-select-checkbox');
        if (chk) chk.checked = false;
    });

    updateQuickDockUI();
}

function changeTopicDifficulty(topicId, level, delta) {
    const cfg = window.selectedTopicMap.get(topicId);
    if (!cfg) return;

    cfg[level] = Math.max(0, (cfg[level] || 0) + delta);

    // Если все три уровня стали равны 0, ставим хотя бы 1 среднюю
    if (cfg.easy === 0 && cfg.medium === 0 && cfg.hard === 0) {
        cfg.medium = 1;
    }

    updateQuickDockUI();
}

function setTopicDifficultyDirect(topicId, level, val) {
    const cfg = window.selectedTopicMap.get(topicId);
    if (!cfg) return;

    let num = parseInt(val);
    if (isNaN(num) || num < 0) num = 0;
    cfg[level] = num;

    let total = 0;
    window.selectedTopicMap.forEach(c => total += (c.easy + c.medium + c.hard));
    const totalEl = document.getElementById('dock-total-tasks');
    if (totalEl) totalEl.innerText = `${total}`;
    const btnCounter = document.getElementById('dock-btn-counter');
    if (btnCounter) btnCounter.innerText = `${total}`;
}

async function applyAdaptiveDifficultyDistribution() {
    if (window.selectedTopicMap.size === 0) return;
    if (!currentStudentId) return;

    for (const [topicId, cfg] of window.selectedTopicMap.entries()) {
        let total = cfg.easy + cfg.medium + cfg.hard;
        if (total <= 0) total = 6;

        try {
            const quotas = await ApiService.getAdaptiveQuotas(currentStudentId, total, topicId);
            if (quotas) {
                cfg.easy = quotas.easy;
                cfg.medium = quotas.medium;
                cfg.hard = quotas.hard;
            }
        } catch (e) {
            console.warn("Фоллбэк на локальное распределение для темы " + topicId, e);
        }
    }

    updateQuickDockUI();
}

function updateQuickDockUI() {
    const dock = document.getElementById('quick-topic-dock');
    if (!dock) return;

    if (window.selectedTopicMap.size === 0) {
        dock.style.display = 'none';
        const list = document.getElementById('dock-selected-topics-list');
        if (list) list.innerHTML = '';
        return;
    }

    dock.style.display = 'flex';

    let totalTasks = 0;
    window.selectedTopicMap.forEach(cfg => totalTasks += (cfg.easy + cfg.medium + cfg.hard));

    const lblTopics = document.getElementById('dock-topics-count');
    if (lblTopics) lblTopics.innerText = `Выбрано тем: ${window.selectedTopicMap.size}`;

    const lblTotal = document.getElementById('dock-total-tasks');
    if (lblTotal) lblTotal.innerText = `${totalTasks}`;

    const btnCounter = document.getElementById('dock-btn-counter');
    if (btnCounter) btnCounter.innerText = `${totalTasks}`;

    const listContainer = document.getElementById('dock-selected-topics-list');
    if (!listContainer) return;

    // Учитываем текущее состояние сворачивания плашки
    listContainer.style.display = isDockCollapsed ? 'none' : 'flex';

    let rowsHtml = '';
    window.selectedTopicMap.forEach((cfg, topicId) => {
        const meta = (typeof allCurriculumTopics !== 'undefined' && Array.isArray(allCurriculumTopics))
            ? allCurriculumTopics.find(t => t.id === topicId)
            : null;

        const topicTitle = meta ? meta.name : topicId;
        const topicGrade = meta && meta.grade ? `${meta.grade} кл` : '';

        rowsHtml += `
            <div style="display: flex; justify-content: space-between; align-items: center; background: rgba(255, 255, 255, 0.06); border: 1px solid rgba(255, 255, 255, 0.12); border-radius: 10px; padding: 8px 12px; gap: 10px; flex-wrap: wrap;">
                <div style="display: flex; align-items: center; gap: 8px; flex: 1; min-width: 200px;">
                    ${topicGrade ? `<span style="font-size: 10px; font-weight: 700; background: rgba(255,255,255,0.18); color: #93c5fd; padding: 2px 6px; border-radius: 4px;">${topicGrade}</span>` : ''}
                    <span style="font-size: 13px; font-weight: 600; color: #f8fafc;" title="${escapeHtml(topicTitle)}">
                        ${escapeHtml(topicTitle)}
                    </span>
                </div>

                <div style="display: flex; align-items: center; gap: 12px;">
                    <!-- Легкие -->
                    <div class="diff-counter-pill diff-pill-easy" title="Базовый уровень (типовые примеры)">
                        <span class="diff-pill-label">🟢 Баз:</span>
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'easy', -1)">−</button>
                        <input type="number" min="0" max="50" class="input-step" value="${cfg.easy}" onchange="setTopicDifficultyDirect('${topicId}', 'easy', this.value)">
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'easy', 1)">+</button>
                    </div>

                    <!-- Средние -->
                    <div class="diff-counter-pill diff-pill-medium" title="Средний уровень (программные задачи)">
                        <span class="diff-pill-label">🟡 Ср:</span>
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'medium', -1)">−</button>
                        <input type="number" min="0" max="50" class="input-step" value="${cfg.medium}" onchange="setTopicDifficultyDirect('${topicId}', 'medium', this.value)">
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'medium', 1)">+</button>
                    </div>

                    <!-- Сложные -->
                    <div class="diff-counter-pill diff-pill-hard" title="Сложный уровень (ЦТ / часть B)">
                        <span class="diff-pill-label">🔴 Сл:</span>
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'hard', -1)">−</button>
                        <input type="number" min="0" max="50" class="input-step" value="${cfg.hard}" onchange="setTopicDifficultyDirect('${topicId}', 'hard', this.value)">
                        <button type="button" class="btn-step" onclick="changeTopicDifficulty('${topicId}', 'hard', 1)">+</button>
                    </div>

                    <button type="button" 
                            style="background: transparent; border: none; color: #f87171; font-size: 16px; cursor: pointer; padding: 0 4px; font-weight: bold;"
                            title="Убрать тему"
                            onclick="removeSelectedTopic('${topicId}')">✕</button>
                </div>
            </div>
        `;
    });

    listContainer.innerHTML = rowsHtml;
}

// Переменная состояния сворачивания плашки
let isDockCollapsed = false;

function toggleDockCollapse() {
    isDockCollapsed = !isDockCollapsed;
    const listContainer = document.getElementById('dock-selected-topics-list');
    const toggleBtn = document.getElementById('btn-dock-toggle-collapse');
    const dock = document.getElementById('quick-topic-dock');

    if (listContainer && toggleBtn && dock) {
        if (isDockCollapsed) {
            listContainer.style.display = 'none';
            toggleBtn.innerText = '▲';
            toggleBtn.title = 'Развернуть список тем';
            dock.style.padding = '8px 18px';
        } else {
            listContainer.style.display = 'flex';
            toggleBtn.innerText = '▼';
            toggleBtn.title = 'Свернуть список тем';
            dock.style.padding = '12px 18px';
        }
    }
}

async function generateFromSelectedTopics() {
    if (window.selectedTopicMap.size === 0) return;
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    let totalTasks = 0;
    const topicConfigsArray = [];

    window.selectedTopicMap.forEach((cfg, topicId) => {
        const sum = cfg.easy + cfg.medium + cfg.hard;
        if (sum > 0) {
            totalTasks += sum;
            topicConfigsArray.push({
                topicId: topicId,
                easy: cfg.easy,
                medium: cfg.medium,
                hard: cfg.hard
            });
        }
    });

    if (totalTasks === 0) return alert("Укажите хотя бы одну задачу для генерации.");

    if (currentMode !== 'generator') toggleView();

    const promptInput = document.getElementById('prompt');
    if (promptInput) {
        promptInput.value = `Сформировать урок: ${topicConfigsArray.length} тем (всего ${totalTasks} задач).`;
    }

    const lessonTitle = document.getElementById('lesson-header-title');
    const lessonDesc = document.getElementById('lesson-header-desc');
    if (lessonTitle) lessonTitle.innerText = `Практическая работа (${totalTasks} заданий)`;
    if (lessonDesc) lessonDesc.innerText = `Тем в работе: ${topicConfigsArray.length}. Нажмите «Принять и перейти к решению» для проставления попыток.`;

    const btn = document.getElementById('generate-btn');
    const bgPanel = document.getElementById('bg-generation-panel');
    const bgStatusText = document.getElementById('bg-gen-status-text');
    const bgPct = document.getElementById('bg-gen-pct');
    const bgFill = document.getElementById('bg-gen-progress-fill');

    if (activeJobPollTimer) clearInterval(activeJobPollTimer);

    btn.disabled = true;
    bgPanel.style.display = "block";
    bgStatusText.innerText = "Формирование заданий по уровням сложности...";
    bgPct.innerText = "5%";
    bgFill.style.width = "5%";
    bgFill.style.background = "var(--primary)";

    document.getElementById('incoming-tasks-banner').style.display = "none";
    const detailedDesc = student ? `${student.desc}. Особенности: ${student.notes || 'нет'}` : "";

    try {
        const data = await ApiService.startAiGeneration({
            StudentId: student.id,
            StudentGrade: student.grade,
            StudentDesc: detailedDesc,
            TeacherPrompt: `Сформировать урок по матрице сложности (${totalTasks} задач)`,
            RequestedTaskCount: totalTasks,
            TopicConfigs: topicConfigsArray
        });

        const immError = data.immediateError || data.ImmediateError;
        if (immError) {
            btn.disabled = false;
            bgPanel.style.display = "none";
            alert("Ошибка: " + immError);
            return;
        }

        const targetJobId = data.jobId || data.JobId;
        if (!targetJobId) throw new Error("Сервер не вернул jobId.");

        pollGenerationStatus(targetJobId);
    } catch (e) {
        console.error(e);
        btn.disabled = false;
        bgPanel.style.display = "none";
        alert("Не удалось запустить генерацию: " + e.message);
    }
}

async function toggleTopicActive(topicId) {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;
    if (!student.disabledTopics) student.disabledTopics = [];

    const idx = student.disabledTopics.indexOf(topicId);
    if (idx > -1) student.disabledTopics.splice(idx, 1);
    else student.disabledTopics.push(topicId);

    try {
        await ApiService.updateStudent(student);
        localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        renderTopicsGridOnly();
    } catch (e) {
        console.error("Ошибка сохранения статуса темы:", e);
    }
}

function updateViewVisibility() {
    document.getElementById('view-home').style.display = (currentMode === 'home') ? 'block' : 'none';
    document.getElementById('view-dashboard').style.display = (currentMode === 'dashboard') ? 'block' : 'none';
    document.getElementById('view-generator').style.display = (currentMode === 'generator') ? 'block' : 'none';
    document.getElementById('view-metric-detail').style.display = (currentMode === 'metric-detail') ? 'block' : 'none';
    document.getElementById('view-mistakes-workout').style.display = (currentMode === 'mistakes-workout') ? 'block' : 'none';

    const hwView = document.getElementById('view-homework');
    if (hwView) hwView.style.display = (currentMode === 'homework') ? 'block' : 'none';
}

function toggleView() {
    currentMode = (currentMode === 'generator') ? 'dashboard' : 'generator';
    const btn = document.getElementById('btn-toggle-view');
    if (currentMode === 'generator') {
        btn.innerText = '← К списку тем';
        btn.className = 'btn-secondary';
    } else {
        btn.innerText = 'Сгенерировать задания';
        btn.className = 'btn-primary';
        renderTopicsGridOnly();
    }
    updateViewVisibility();
}

async function sendRequest() {
    const prompt = document.getElementById('prompt').value.trim();
    if (!prompt) return alert("Введите запрос для нейросети");

    const student = students.find(s => s.id === currentStudentId);
    const btn = document.getElementById('generate-btn');
    const bgPanel = document.getElementById('bg-generation-panel');
    const bgStatusText = document.getElementById('bg-gen-status-text');
    const bgPct = document.getElementById('bg-gen-pct');
    const bgFill = document.getElementById('bg-gen-progress-fill');

    if (activeJobPollTimer) clearInterval(activeJobPollTimer);

    btn.disabled = true;
    btn.innerText = "Генерация запущена...";

    bgPanel.style.display = "block";
    bgStatusText.innerText = "Инициализация запроса...";
    bgPct.innerText = "5%";
    bgFill.style.width = "5%";
    bgFill.style.background = "var(--primary)";

    document.getElementById('incoming-tasks-banner').style.display = "none";
    const detailedDesc = student ? `${student.desc}. Особенности: ${student.notes || 'нет'}` : "";

    try {
        // Извлекаем число задач из текста запроса, если оно указано пользователем
        const countMatch = prompt.match(/(\d+)\s*(?:задач|задан|пример|упражнен)/i);
        const parsedCount = countMatch ? parseInt(countMatch[1]) : 0;
        const topicIdsArray = Array.from(selectedTopicIds);

        const data = await ApiService.startAiGeneration({
            StudentId: currentStudentId || 0,
            StudentGrade: student ? student.grade : 9,
            StudentDesc: detailedDesc,
            TeacherPrompt: prompt,
            RequestedTaskCount: parsedCount,
            SelectedTopicIds: topicIdsArray
        });

        const immError = data.immediateError || data.ImmediateError;
        if (immError) {
            btn.disabled = false;
            btn.innerText = "Сгенерировать";
            bgPanel.style.display = "none";
            alert("Ошибка: " + immError);
            return;
        }

        const targetJobId = data.jobId || data.JobId;
        if (!targetJobId) throw new Error("Сервер не вернул jobId.");

        pollGenerationStatus(targetJobId);
    } catch (err) {
        console.error(err);
        btn.disabled = false;
        btn.innerText = "Сгенерировать";
        bgPanel.style.display = "none";
        alert("Не удалось запустить генерацию: " + err.message);
    }
}

function pollGenerationStatus(jobId) {
    sessionStorage.setItem('active_generation_job_id', jobId);
    const btn = document.getElementById('generate-btn');
    const bgPanel = document.getElementById('bg-generation-panel');
    const bgStatusText = document.getElementById('bg-gen-status-text');
    const bgPct = document.getElementById('bg-gen-pct');
    const bgFill = document.getElementById('bg-gen-progress-fill');

    activeJobPollTimer = setInterval(async () => {
        try {
            const job = await ApiService.getJobStatus(jobId);

            // P1.13: Если сессия истекла — немедленно останавливаем опрос
            if (!job || job.unauthorized) {
                clearInterval(activeJobPollTimer);
                sessionStorage.removeItem('active_generation_job_id');
                btn.disabled = false;
                bgPanel.style.display = "none";
                return;
            }

            const pct = job.ProgressPercent || job.progressPercent || 0;
            const text = job.StatusText || job.statusText || "Обработка...";
            const isCompleted = job.IsCompleted !== undefined ? job.IsCompleted : job.isCompleted;
            const hasError = job.HasError !== undefined ? job.HasError : job.hasError;
            const result = job.Result || job.result;

            bgPct.innerText = `${pct}%`;
            bgFill.style.width = `${pct}%`;
            bgStatusText.innerText = text;

            if (isCompleted) {
                clearInterval(activeJobPollTimer);
                sessionStorage.removeItem('active_generation_job_id');
                btn.disabled = false;
                btn.innerText = "Сгенерировать";
                bgPanel.style.display = "none";

                if (hasError) {
                    alert("Ошибка генерации: " + (job.ErrorMessage || job.errorMessage || "Сбой"));
                    return;
                }

                const receivedTasks = (result && (result.Tasks || result.tasks)) ? (result.Tasks || result.tasks) : [];
                const jobStatusText = job.StatusText || job.statusText || "";
                const resultMessage = result
                    ? (result.Message || result.message || "")
                    : "";
                const isPartialStatus = /частичн|заказ не выполнен/i.test(jobStatusText);
                const diagnosticMessage = resultMessage || (isPartialStatus ? jobStatusText : "");

                if (receivedTasks.length === 0) {
                    currentGenerationAudit = result ? (result.GenerationAudit || result.generationAudit || null) : null;
                    document.getElementById('response-container').style.display = 'block';
                    renderGeneratedTasksView();
                    renderGenerationAudit(currentGenerationAudit);
                    switchGenerationResultTab('audit');
                    document.getElementById('review-controls').style.display = 'none';
                    document.getElementById('save-results-btn').style.display = 'none';
                    if (!currentGenerationAudit) alert(diagnosticMessage || "Не удалось сформировать задания.");
                    return;
                }

                // A partial result must never look like a completed assignment.
                const requestedMatch = diagnosticMessage.match(/сформировано\s+(\d+)\s+из\s+(\d+)/i);
                const isPartialResult = requestedMatch
                    ? parseInt(requestedMatch[1], 10) < parseInt(requestedMatch[2], 10)
                    : /НЕПОЛНЫЙ РЕЗУЛЬТАТ/i.test(diagnosticMessage) || isPartialStatus;

                const lessonTitle = document.getElementById('lesson-header-title');
                const lessonDesc = document.getElementById('lesson-header-desc');
                if (lessonTitle) {
                    lessonTitle.innerText = isPartialResult
                        ? `Практическая работа (${receivedTasks.length} из ${requestedMatch ? requestedMatch[2] : "заказанных"} заданий)`
                        : `Практическая работа (${receivedTasks.length} заданий)`;
                }
                if (lessonDesc && isPartialResult) {
                    lessonDesc.innerText = diagnosticMessage || "Сформирован неполный результат. Проверьте количество заданий и квоты.";
                }

                incomingGeneratedTasks = receivedTasks;
                incomingGenerationAudit = result ? (result.GenerationAudit || result.generationAudit || null) : null;

                if (isPartialResult) {
                    alert(diagnosticMessage || `Сформировано только ${receivedTasks.length} заданий. Заказ выполнен не полностью.`);
                }

                if (!rawGeneratedTasks || rawGeneratedTasks.length === 0) {
                    rawGeneratedTasks = incomingGeneratedTasks;
                    incomingGeneratedTasks = [];
                    currentGenerationAudit = incomingGenerationAudit;
                    incomingGenerationAudit = null;
                    document.getElementById('response-container').style.display = 'block';
                    renderGeneratedTasksView();
                    renderGenerationAudit(currentGenerationAudit);
                    switchGenerationResultTab('tasks');
                    document.getElementById('review-controls').style.display = 'flex';
                } else {
                    showIncomingTasksBanner();
                }
            }
        } catch (e) {
            clearInterval(activeJobPollTimer);
            btn.disabled = false;
            btn.innerText = "Сгенерировать";
            bgPanel.style.display = "none";
            console.error("Сбой опроса:", e);
        }
    }, 1500);
}

function showIncomingTasksBanner() {
    const banner = document.getElementById('incoming-tasks-banner');
    const desc = document.getElementById('incoming-banner-desc');

    const evaluatedCount = getEvaluatedTasksCount();
    const totalCurrent = rawGeneratedTasks.length;
    const newCount = incomingGeneratedTasks.length;

    desc.innerText = `Сгенерировано ${newCount} новых задач. В текущем блоке оценено: ${evaluatedCount} из ${totalCurrent}.`;
    banner.style.display = "block";
    banner.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
}

function getEvaluatedTasksCount() {
    const rows = document.querySelectorAll('#response-content .task-row');
    let count = 0;
    rows.forEach(r => {
        if (r.querySelector('.attempt-circle.active') || r.querySelector('.give-up-btn.active')) {
            count++;
        }
    });
    return count;
}

async function applySaveAndSwitchToNew() {
    const evaluatedCount = getEvaluatedTasksCount();

    if (evaluatedCount > 0) {
        const rows = document.querySelectorAll('#response-content .task-row');
        const submissionItems = [];

        rows.forEach(row => {
            const active = row.querySelector('.attempt-circle.active');
            const gaveUp = row.querySelector('.give-up-btn.active');
            const idx = parseInt(row.dataset.taskIndex);
            const originalTask = rawGeneratedTasks[idx];

            if ((active || gaveUp) && originalTask) {
                submissionItems.push({
                    taskId: originalTask.TaskId,
                    topicId: originalTask.TopicId || "general",
                    difficulty: originalTask.Difficulty || "Средний",
                    text: originalTask.Question,
                    solution: `${originalTask.Solution}\nОтвет: ${originalTask.Answer}`,
                    attempt: active ? parseInt(active.dataset.attempt) : null,
                    gaveUp: !!gaveUp
                });
            }
        });

        try {
            const updatedStudent = await ApiService.saveTaskSessionResults(currentStudentId, submissionItems);
            const localIdx = students.findIndex(s => s.id === currentStudentId);
            if (localIdx > -1) {
                students[localIdx] = updatedStudent;
                localStorage.setItem('tutor_students_backup', JSON.stringify(students));
            }
        } catch (e) {
            console.error("Ошибка автосохранения:", e);
            alert("Предупреждение: не удалось сохранить предыдущие оценки: " + e.message);
        }
    }

    rawGeneratedTasks = incomingGeneratedTasks;
    incomingGeneratedTasks = [];
    currentGenerationAudit = incomingGenerationAudit;
    incomingGenerationAudit = null;

    document.getElementById('incoming-tasks-banner').style.display = "none";
    document.getElementById('response-container').style.display = "block";
    renderGeneratedTasksView();
    renderGenerationAudit(currentGenerationAudit);
    switchGenerationResultTab('tasks');
    document.getElementById('review-controls').style.display = "flex";
    document.getElementById('save-results-btn').style.display = "none";

    alert(evaluatedCount > 0
        ? `Успешно сохранено задач: ${evaluatedCount}! Открыт новый блок заданий.`
        : `Открыт новый блок заданий (${rawGeneratedTasks.length} шт.).`);
}

function applyAppendIncomingTasks() {
    // 1. Сохраняем текущие проставленные отметки перед перерисовкой DOM
    const savedEvaluations = {};
    document.querySelectorAll('#response-content .task-row').forEach(row => {
        const taskId = row.dataset.taskId;
        const activeCircle = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');
        if (activeCircle) savedEvaluations[taskId] = { attempt: activeCircle.dataset.attempt };
        else if (gaveUp) savedEvaluations[taskId] = { gaveUp: true };
    });

    // 2. Добавляем поступившие задачи
    rawGeneratedTasks = rawGeneratedTasks.concat(incomingGeneratedTasks);
    incomingGeneratedTasks = [];
    currentGenerationAudit = mergeGenerationAudits(currentGenerationAudit, incomingGenerationAudit);
    incomingGenerationAudit = null;

    document.getElementById('incoming-tasks-banner').style.display = "none";
    renderGeneratedTasksView();
    renderGenerationAudit(currentGenerationAudit);
    acceptAndParseTasks();

    // 3. Восстанавливаем оценки в DOM
    document.querySelectorAll('#response-content .task-row').forEach(row => {
        const taskId = row.dataset.taskId;
        if (savedEvaluations[taskId]) {
            if (savedEvaluations[taskId].attempt) {
                const circle = row.querySelector(`.attempt-circle[data-attempt="${savedEvaluations[taskId].attempt}"]`);
                if (circle) circle.classList.add('active');
            } else if (savedEvaluations[taskId].gaveUp) {
                const gaveUpBtn = row.querySelector('.give-up-btn');
                if (gaveUpBtn) gaveUpBtn.classList.add('active');
            }
        }
    });

    alert(`Новые задания добавлены в конец списка (всего: ${rawGeneratedTasks.length}).`);
}

async function applySendRemainingAndIncomingToHW() {
    if (!incomingGeneratedTasks || incomingGeneratedTasks.length === 0) {
        return alert("Нет новых сгенерированных заданий.");
    }

    const rows = document.querySelectorAll('#response-content .task-row');
    const solvedItems = [];
    const homeworkTasks = [];

    rows.forEach(row => {
        const active = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');
        const idx = parseInt(row.dataset.taskIndex);
        const originalTask = rawGeneratedTasks[idx];

        if (!originalTask) return;

        if (active || gaveUp) {
            solvedItems.push({
                taskId: originalTask.TaskId,
                topicId: originalTask.TopicId || "general",
                difficulty: originalTask.Difficulty || "Средний",
                text: originalTask.Question,
                solution: `${originalTask.Solution}\nОтвет: ${originalTask.Answer}`,
                attempt: active ? parseInt(active.dataset.attempt) : null,
                gaveUp: !!gaveUp
            });
        } else {
            homeworkTasks.push({
                taskId: originalTask.TaskId,
                topicId: originalTask.TopicId || "general",
                topic: originalTask.Topic || "Математика",
                difficulty: originalTask.Difficulty || "Средний",
                question: originalTask.Question,
                solution: originalTask.Solution,
                answer: originalTask.Answer
            });
        }
    });

    incomingGeneratedTasks.forEach(task => {
        homeworkTasks.push({
            taskId: task.TaskId,
            topicId: task.TopicId || "general",
            topic: task.Topic || "Математика",
            difficulty: task.Difficulty || "Средний",
            question: task.Question,
            solution: task.Solution,
            answer: task.Answer
        });
    });

    try {
        if (solvedItems.length > 0) {
            await ApiService.saveTaskSessionResults(currentStudentId, solvedItems);
        }

        const updatedStudent = await ApiService.assignHomework(currentStudentId, homeworkTasks);

        const localIdx = students.findIndex(s => s.id === currentStudentId);
        if (localIdx > -1) {
            students[localIdx] = updatedStudent;
            localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        }

        alert(`Готово! Решено на уроке: ${solvedItems.length}. В ДЗ отправлено: ${homeworkTasks.length} шт.`);

        incomingGeneratedTasks = [];
        rawGeneratedTasks = [];
        document.getElementById('incoming-tasks-banner').style.display = "none";
        document.getElementById('response-container').style.display = "none";
        selectStudent(currentStudentId);
    } catch (err) {
        console.error("Ошибка отправки в ДЗ:", err);
        alert("Ошибка: " + err.message);
    }
}

function dismissIncomingTasks() {
    if (confirm("Отклонить сгенерированные новые задания?")) {
        incomingGeneratedTasks = [];
        incomingGenerationAudit = null;
        document.getElementById('incoming-tasks-banner').style.display = "none";
    }
}

function renderGeneratedTasksView() {
    const content = document.getElementById('response-content');
    content.innerHTML = '';

    if (!rawGeneratedTasks || rawGeneratedTasks.length === 0) {
        content.innerHTML = '<div style="text-align:center; padding:25px; color:var(--text-muted);">Все задания были удалены. Вы можете сгенерировать новый блок.</div>';
        document.getElementById('review-controls').style.display = 'none';
        document.getElementById('save-results-btn').style.display = 'none';
        return;
    }

    const isSolveMode = document.getElementById('save-results-btn').style.display === 'block';

    const ul = document.createElement('ul');
    ul.id = 'generated-tasks-ul';
    ul.style.listStyle = 'none';
    ul.style.padding = '0';

    const difficultyColors = { 'Базовый': '#10b981', 'Средний': '#f59e0b', 'Сложный': '#ef4444' };

    rawGeneratedTasks.forEach((t, idx) => {
        const li = document.createElement('li');
        li.className = 'task-row';
        li.dataset.taskId = t.TaskId;
        li.dataset.taskIndex = idx;

        const diff = t.Difficulty || 'Средний';
        const diffColor = difficultyColors[diff] || '#64748b';

        li.innerHTML = `
            <div class="task-content">
                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px;">
                    <span style="font-size: 11px; color: var(--text-muted); font-weight: 600;">
                        [${escapeHtml(t.Topic || 'Без темы')}] <span style="opacity: 0.6;">(${escapeHtml(t.TaskId)})</span>
                    </span>
                    <div style="display: flex; align-items: center; gap: 8px;">
                        <span style="font-size: 11px; font-weight: 700; color: white; background: ${diffColor}; padding: 2px 8px; border-radius: 4px;">
                            ${escapeHtml(diff)}
                        </span>
                        <button type="button" class="btn-task-delete" title="Удалить это задание из списка" onclick="removeGeneratedTask(${idx})">
                            🗑️
                        </button>
                    </div>
                </div>
                <div class="task-question-text"><strong>№${idx + 1}.</strong> ${escapeHtml(t.Question)}</div>
                <details class="task-solution-details">
                    <summary class="task-solution-summary">🔍 Показать решение и ответ</summary>
                    ${renderStructuredSolutionHtml(t)}
                </details>
            </div>
            <div class="task-actions" style="${isSolveMode ? 'display: flex;' : 'display: none;'}">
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
        ul.appendChild(li);
    });

    content.appendChild(ul);
    ul.onclick = handleAttemptClick;
    if (typeof triggerMathJax === 'function') triggerMathJax([content]);
}

function removeGeneratedTask(index) {
    if (index < 0 || index >= rawGeneratedTasks.length) return;

    const savedEvaluations = {};
    document.querySelectorAll('#response-content .task-row').forEach(row => {
        const taskId = row.dataset.taskId;
        const activeCircle = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');
        if (activeCircle) savedEvaluations[taskId] = { attempt: activeCircle.dataset.attempt };
        else if (gaveUp) savedEvaluations[taskId] = { gaveUp: true };
    });

    rawGeneratedTasks.splice(index, 1);
    renderGeneratedTasksView();

    document.querySelectorAll('#response-content .task-row').forEach(row => {
        const taskId = row.dataset.taskId;
        if (savedEvaluations[taskId]) {
            if (savedEvaluations[taskId].attempt) {
                const circle = row.querySelector(`.attempt-circle[data-attempt="${savedEvaluations[taskId].attempt}"]`);
                if (circle) circle.classList.add('active');
            } else if (savedEvaluations[taskId].gaveUp) {
                const gaveUpBtn = row.querySelector('.give-up-btn');
                if (gaveUpBtn) gaveUpBtn.classList.add('active');
            }
        }
    });
}

function acceptAndParseTasks() {
    const reviewControls = document.getElementById('review-controls');
    if (reviewControls) reviewControls.style.display = 'none';

    const statusText = document.getElementById('status-text');
    if (statusText) {
        statusText.style.display = "inline-block";
        statusText.innerText = "⚡ Режим решения (отметьте результат)";
        statusText.style.background = "#dcfce7";
        statusText.style.color = "#166534";
    }

    document.querySelectorAll('#response-content .task-actions').forEach(el => el.style.display = 'flex');

    const saveBtn = document.getElementById('save-results-btn');
    if (saveBtn) saveBtn.style.display = 'block';

    const btnSendHw = document.getElementById('btn-send-hw-remaining');
    if (btnSendHw) btnSendHw.style.display = 'block';
}

function handleAttemptClick(e) {
    const row = e.target.closest('.task-row');
    if (!row) return;

    if (e.target.classList.contains('attempt-circle')) {
        row.querySelectorAll('.attempt-circle').forEach(b => b.classList.remove('active'));
        row.querySelector('.give-up-btn').classList.remove('active');
        e.target.classList.add('active');
    } else if (e.target.classList.contains('give-up-btn')) {
        row.querySelectorAll('.attempt-circle').forEach(b => b.classList.remove('active'));
        e.target.classList.add('active');
    }
}

async function saveMetricsToDB() {
    const rows = document.querySelectorAll('#response-content .task-row');
    const submissionItems = [];

    rows.forEach(row => {
        const active = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');
        const idx = parseInt(row.dataset.taskIndex);
        const originalTask = rawGeneratedTasks[idx];

        if ((active || gaveUp) && originalTask) {
            submissionItems.push({
                taskId: originalTask.TaskId,
                attempt: active ? parseInt(active.dataset.attempt) : null,
                gaveUp: !!gaveUp
            });
        }
    });

    if (submissionItems.length === 0) return alert("Отметьте результаты хотя бы для одного задания!");

    const saveBtn = document.getElementById('save-results-btn');
    saveBtn.disabled = true;
    saveBtn.innerText = "Сохранение...";

    try {
        const updatedStudent = await ApiService.saveTaskSessionResults(currentStudentId, submissionItems);

        const localIdx = students.findIndex(s => s.id === currentStudentId);
        if (localIdx > -1) {
            students[localIdx] = updatedStudent;
            localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        }

        alert("Успешно сохранено в профиль ученика!");
        rawGeneratedTasks = [];
        document.getElementById('response-container').style.display = 'none';
        selectStudent(currentStudentId);
    } catch (err) {
        console.error(err);
        alert("Ошибка при сохранении: " + err.message);
    } finally {
        saveBtn.disabled = false;
        saveBtn.innerText = "💾 Сохранить решённые в профиль";
    }
}

async function applyAdaptivePrompt() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    const promptArea = document.getElementById('prompt');
    promptArea.value = `Адаптивный подбор: 12 заданий по персональной траектории (Разминка базы -> Отработка пробелов -> Challenge) для ученика ${student.name}.`;

    sendRequest();
}

async function copyTasksForStudent() {
    if (!rawGeneratedTasks || rawGeneratedTasks.length === 0) {
        return alert("Нет доступных заданий для копирования.");
    }

    const student = students.find(s => s.id === currentStudentId);
    let messageText = student ? `Задания для ${student.name}:\n\n` : `Задания по математике:\n\n`;

    rawGeneratedTasks.forEach((t, index) => {
        const clean = formatMathForMessenger(t.Question);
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

        const btn = document.getElementById('btn-copy-tasks');
        const prevText = btn.innerHTML;
        btn.innerHTML = "✅ Скопировано!";
        btn.style.backgroundColor = "#dcfce7";
        btn.style.color = "#15803d";

        setTimeout(() => {
            btn.innerHTML = prevText;
            btn.style.backgroundColor = "";
            btn.style.color = "";
        }, 2000);
    } catch (err) {
        console.error("Ошибка копирования: ", err);
        alert("Не удалось скопировать текст в буфер обмена.");
    }
}

function openMetricDetail(topicId, topicName) {
    currentDetailTopicId = topicId;
    currentDetailTopicTitle = topicName || topicId;
    currentMode = 'metric-detail';

    document.getElementById('detail-topic-title').innerText = `Тема: ${currentDetailTopicTitle}`;
    document.getElementById('filter-attempt').value = 'all';
    document.getElementById('sort-date').value = 'desc';
    document.getElementById('sort-attempt').value = 'none';

    updateViewVisibility();
    renderMetricDetailTasks();
}

function closeMetricDetail() {
    currentMode = 'dashboard';
    currentDetailTopicId = null;
    currentDetailTopicTitle = '';
    updateViewVisibility();
    renderTopicsGridOnly();
}

function renderMetricDetailTasks() {
    const listContainer = document.getElementById('metric-tasks-list');
    listContainer.innerHTML = '';

    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    let metric = null;
    if (student.metrics) {
        metric = student.metrics[currentDetailTopicId];
        if (!metric) {
            const meta = allCurriculumTopics.find(t => t.id === currentDetailTopicId || t.name === currentDetailTopicTitle);
            if (meta && student.metrics[meta.name]) metric = student.metrics[meta.name];
            else if (meta && student.metrics[meta.id]) metric = student.metrics[meta.id];
            else if (student.metrics[currentDetailTopicTitle]) metric = student.metrics[currentDetailTopicTitle];
        }
    }

    const tasks = metric?.tasks || [];
    const statBox = document.getElementById('detail-metric-stat');
    if (metric) {
        const pct = metric.total > 0 ? ((metric.score / metric.total) * 100).toFixed(1) : 0;
        statBox.innerText = `Всего: ${metric.total} | Успешность: ${pct}% (${metric.score.toFixed(1)} / ${metric.total})`;
    } else {
        statBox.innerText = `Всего: 0 | Успешность: 0%`;
    }

    if (tasks.length === 0) {
        listContainer.innerHTML = `<div style="text-align: center; padding: 40px; color: var(--text-muted);">Заданий пока нет.</div>`;
        return;
    }

    const filterAttempt = document.getElementById('filter-attempt').value;
    let filteredTasks = tasks.filter(t => {
        if (filterAttempt === 'all') return true;
        if (filterAttempt === 'gaveup') return t.gaveUp === true;
        return t.attempt === parseInt(filterAttempt) && !t.gaveUp;
    });

    const sortDate = document.getElementById('sort-date').value;
    const sortAttempt = document.getElementById('sort-attempt').value;

    filteredTasks.sort((a, b) => {
        if (sortAttempt !== 'none') {
            const getWeight = (item) => (item.gaveUp ? 99 : (item.attempt || 98));
            const wA = getWeight(a), wB = getWeight(b);
            if (wA !== wB) return (sortAttempt === 'best') ? wA - wB : wB - wA;
        }
        const dateA = new Date(a.date).getTime(), dateB = new Date(b.date).getTime();
        return (sortDate === 'desc') ? dateB - dateA : dateA - dateB;
    });

    filteredTasks.forEach((t, idx) => {
        const card = document.createElement('div');
        card.className = 'history-task-card';

        const diff = t.difficulty || t.Difficulty || "Средний";
        const diffBadgeStyle = diff === 'Сложный'
            ? 'background:#fee2e2; color:#b91c1c;'
            : (diff === 'Базовый' ? 'background:#dcfce7; color:#15803d;' : 'background:#fef3c7; color:#b45309;');

        const d = new Date(t.date);
        const dateStr = d.toLocaleDateString('ru-RU', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });

        let badgeHtml = t.gaveUp
            ? `<span class="badge-attempt badge-gaveup">Сдался ❌</span>`
            : (t.attempt ? `<span class="badge-attempt badge-attempt-${t.attempt}">С ${t.attempt}-й попытки</span>` : `<span class="badge-attempt">Не отмечено</span>`);

        let historyProgressionHtml = "";
        if (t.history && t.history.length > 1) {
            const chain = t.history.map(h => h.gaveUp ? `<span style="color:var(--danger)">Сдался</span>` : `<span>${h.attempt}-я</span>`).join(" ➔ ");
            historyProgressionHtml = `<div style="font-size: 11px; margin-top: 4px; color: var(--text-muted);">Динамика: <b>${chain}</b></div>`;
        }

        const solutionHtml = (t.solution || t.Solution || t.structuredSolution || t.StructuredSolution) ? `
            <details class="task-solution-details" style="margin-top: 8px;">
                <summary class="task-solution-summary">🔍 Показать сохраненное решение</summary>
                ${renderStructuredSolutionHtml(t)}
            </details>
        ` : '';

        card.innerHTML = `
            <div class="history-task-text">
                <div style="margin-bottom: 4px;">
                    <span style="font-size: 11px; font-weight: 700; padding: 2px 6px; border-radius: 4px; ${diffBadgeStyle}">${diff}</span>
                </div>
                <strong>№${idx + 1}.</strong> ${escapeHtml(t.text)}
                ${solutionHtml}
            </div>
            <div class="history-task-meta">
                ${badgeHtml}
                ${historyProgressionHtml}
                <div class="history-task-date">📅 ${dateStr}</div>
            </div>
        `;
        listContainer.appendChild(card);
    });

    if (typeof triggerMathJax === 'function') triggerMathJax([listContainer]);
}

async function addStudent() {
    const name = document.getElementById('new-student-name').value.trim();
    const grade = parseInt(document.getElementById('new-student-grade').value) || 9;
    const desc = document.getElementById('new-student-desc').value.trim();
    const notes = document.getElementById('new-student-notes').value.trim();

    if (!name) return alert("Введите имя ученика!");

    try {
        const createdStudent = await ApiService.createStudent({
            name,
            grade,
            desc: desc || "Без описания",
            notes,
            disabledTopics: [],
            metrics: {}
        });

        students.push(createdStudent);
        localStorage.setItem('tutor_students_backup', JSON.stringify(students));

        document.getElementById('new-student-name').value = '';
        document.getElementById('new-student-desc').value = '';
        document.getElementById('new-student-notes').value = '';
        document.getElementById('add-student-modal').close();

        renderStudentsList();
        renderHomePage();
        selectStudent(createdStudent.id);
    } catch (e) {
        alert("Не удалось создать ученика: " + e.message);
    }
}

function openEditStudentModal() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;
    document.getElementById('edit-student-name').value = student.name;
    document.getElementById('edit-student-grade').value = student.grade;
    document.getElementById('edit-student-desc').value = student.desc;
    document.getElementById('edit-student-notes').value = student.notes || '';
    document.getElementById('edit-student-modal').showModal();
}

async function saveStudentEdit() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    const name = document.getElementById('edit-student-name').value.trim();
    if (!name) return alert("Имя не может быть пустым!");

    const updatedPayload = {
        ...student,
        name: name,
        grade: parseInt(document.getElementById('edit-student-grade').value) || 9,
        desc: document.getElementById('edit-student-desc').value.trim(),
        notes: document.getElementById('edit-student-notes').value.trim()
    };

    try {
        const serverUpdated = await ApiService.updateStudent(updatedPayload);
        Object.assign(student, serverUpdated);
        localStorage.setItem('tutor_students_backup', JSON.stringify(students));

        document.getElementById('edit-student-modal').close();
        selectStudent(student.id);
    } catch (e) {
        alert("Ошибка сохранения: " + e.message);
    }
}

async function deleteCurrentStudent() {
    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;
    if (!confirm(`Удалить профиль ученика "${student.name}"?`)) return;

    try {
        await ApiService.deleteStudent(currentStudentId);
        students = students.filter(s => s.id !== currentStudentId);
        localStorage.setItem('tutor_students_backup', JSON.stringify(students));

        document.getElementById('edit-student-modal').close();
        openHomePage();
    } catch (e) {
        alert("Ошибка удаления: " + e.message);
    }
}

async function sendRemainingLessonTasksToHW() {
    const rows = document.querySelectorAll('#response-content .task-row');
    const solvedItems = [];
    const homeworkTasks = [];

    rows.forEach(row => {
        const active = row.querySelector('.attempt-circle.active');
        const gaveUp = row.querySelector('.give-up-btn.active');
        const idx = parseInt(row.dataset.taskIndex);
        const originalTask = rawGeneratedTasks[idx];

        if (!originalTask) return;

        if (active || gaveUp) {
            solvedItems.push({
                taskId: originalTask.TaskId,
                topicId: originalTask.TopicId || "general",
                difficulty: originalTask.Difficulty || "Средний",
                text: originalTask.Question,
                solution: `${originalTask.Solution}\nОтвет: ${originalTask.Answer}`,
                attempt: active ? parseInt(active.dataset.attempt) : null,
                gaveUp: !!gaveUp
            });
        } else {
            homeworkTasks.push({
                taskId: originalTask.TaskId,
                topicId: originalTask.TopicId || "general",
                topic: originalTask.Topic || "Математика",
                difficulty: originalTask.Difficulty || "Средний",
                question: originalTask.Question,
                solution: originalTask.Solution,
                answer: originalTask.Answer
            });
        }
    });

    if (homeworkTasks.length === 0) return alert("Все задания уже оценены.");

    if (!confirm(`Сохранить решённые (${solvedItems.length} шт.), а оставшиеся (${homeworkTasks.length} шт.) отправить в ДЗ?`)) {
        return;
    }

    try {
        if (solvedItems.length > 0) {
            await ApiService.saveTaskSessionResults(currentStudentId, solvedItems);
        }

        const updatedStudent = await ApiService.assignHomework(currentStudentId, homeworkTasks);

        const localIdx = students.findIndex(s => s.id === currentStudentId);
        if (localIdx > -1) {
            students[localIdx] = updatedStudent;
            localStorage.setItem('tutor_students_backup', JSON.stringify(students));
        }

        alert(`Готово! Решено: ${solvedItems.length}. В ДЗ: ${homeworkTasks.length}.`);
        rawGeneratedTasks = [];
        document.getElementById('response-container').style.display = 'none';
        selectStudent(currentStudentId);
    } catch (err) {
        console.error(err);
        alert("Ошибка: " + err.message);
    }
}

function openPrintModal() {
    if (!rawGeneratedTasks || rawGeneratedTasks.length === 0) {
        return alert("Сначала сгенерируйте задания.");
    }
    const modal = document.getElementById('print-modal');
    if (modal) modal.showModal();
}

function executeWorksheetPrint() {
    const modal = document.getElementById('print-modal');
    if (modal) modal.close();

    const mode = document.querySelector('input[name="print-mode"]:checked')?.value || 'student';
    const includeScratchpad = document.getElementById('chk-print-scratchpad')?.checked && mode === 'student';

    const student = students.find(s => s.id === currentStudentId);
    const studentName = student ? student.name : "Ученик";
    const studentGrade = student ? `${student.grade} класс` : "";
    const todayStr = new Date().toLocaleDateString('ru-RU', { day: '2-digit', month: '2-digit', year: 'numeric' });

    const printContainer = document.getElementById('print-worksheet-area');
    printContainer.innerHTML = '';

    const header = document.createElement('div');
    header.className = 'print-header';
    header.innerHTML = `
        <div>
            <div class="print-title">${mode === 'student' ? 'Практическая работа по математике' : 'Ключ к практической работе (Репетитор)'}</div>
            <div class="print-meta">Ученик: <b>${escapeHtml(studentName)}</b> ${studentGrade ? `(${studentGrade})` : ''}</div>
        </div>
        <div style="text-align: right;">
            <div class="print-meta">Дата: <b>${todayStr}</b></div>
            <div class="print-meta">Заданий: <b>${rawGeneratedTasks.length}</b></div>
        </div>
    `;
    printContainer.appendChild(header);

    rawGeneratedTasks.forEach((t, idx) => {
        const item = document.createElement('div');
        item.className = 'print-task-item';

        let innerContent = `
            <div class="print-task-number">№${idx + 1}. <span style="font-size: 10pt; font-weight: normal; color: #555;">[${escapeHtml(t.Topic || t.topic || 'Тема')}]</span></div>
            <div class="print-task-text">${escapeHtml(t.Question || t.question)}</div>
        `;

        if (mode === 'tutor') {
            innerContent += `
                <div class="print-solution-block">
                    ${renderStructuredSolutionHtml(t)}
                </div>
            `;
        } else if (includeScratchpad) {
            innerContent += `<div class="print-scratchpad"></div>`;
        }

        item.innerHTML = innerContent;
        printContainer.appendChild(item);
    });

    const renderPromise = (window.MathJax && typeof window.MathJax.typesetPromise === 'function')
        ? window.MathJax.typesetPromise([printContainer])
        : Promise.resolve();

    renderPromise
        .then(() => {
            setTimeout(() => window.print(), 150);
        })
        .catch(err => {
            console.error("Ошибка рендера MathJax перед печатью:", err);
            setTimeout(() => window.print(), 150);
        });
}

async function downloadDataBackup() {
    try {
        const backup = await ApiService.exportBackup();
        const dateStr = new Date().toISOString().slice(0, 10);
        const fileName = `tutor_backup_${dateStr}.json`;

        const blob = new Blob([JSON.stringify(backup, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    } catch (e) {
        alert("Ошибка при скачивании копии: " + e.message);
    }
}

function handleBackupFileSelect(event) {
    const file = event.target.files && event.target.files[0];
    if (!file) return;

    const reader = new FileReader();
    reader.onload = async (e) => {
        try {
            const jsonText = e.target.result;
            const backupData = JSON.parse(jsonText);

            if (!backupData.Students && !backupData.students) {
                return alert("Некорректный файл бэкапа: список учеников не найден.");
            }

            const count = (backupData.Students || backupData.students).length;
            if (!confirm(`Восстановить базу? Будет загружено учеников: ${count}.`)) {
                event.target.value = '';
                return;
            }

            const res = await ApiService.importBackup(backupData);
            alert(res.Message || "База успешно восстановлена!");

            localStorage.removeItem('tutor_students_backup');
            await loadInitialData();
            openHomePage();
        } catch (err) {
            console.error(err);
            alert("Ошибка импорта файла: " + err.message);
        } finally {
            event.target.value = '';
        }
    };
    reader.readAsText(file, "UTF-8");
}

async function logoutTutor() {
    if (confirm("Вы действительно хотите выйти из системы преподавателя?")) {
        await ApiService.logout();
    }
}