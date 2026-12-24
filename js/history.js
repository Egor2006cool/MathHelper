// =========================================================================
// Модуль: Журнал уроков и график динамики баллов ЦТ / ЦЭ (history.js)
// =========================================================================

function switchStudentSubTab(tab) {
    currentStudentSubTab = tab;
    updateStudentSubTabsUI();
}

function updateStudentSubTabsUI() {
    const btnTopics = document.getElementById('btn-view-topics');
    const btnHistory = document.getElementById('btn-view-history');
    const metricsCont = document.getElementById('metrics-container');
    const historyCont = document.getElementById('lesson-history-container');
    const subjectTabs = document.getElementById('subject-tabs-container');

    if (!btnTopics || !btnHistory) return;

    const student = students.find(s => s.id === currentStudentId);
    const sessions = student?.lessonHistory || [];

    const badge = document.getElementById('history-sessions-badge');
    if (badge) badge.innerText = `${sessions.length}`;

    if (currentStudentSubTab === 'topics') {
        btnTopics.className = 'tab-btn active';
        btnHistory.className = 'tab-btn';
        if (metricsCont) metricsCont.style.display = 'block';
        if (historyCont) historyCont.style.display = 'none';
        if (subjectTabs) subjectTabs.style.display = 'flex';
    } else {
        btnTopics.className = 'tab-btn';
        btnHistory.className = 'tab-btn active';
        if (metricsCont) metricsCont.style.display = 'none';
        if (historyCont) historyCont.style.display = 'block';
        if (subjectTabs) subjectTabs.style.display = 'none';
        renderLessonHistory();
    }
}

function renderLessonHistory() {
    const historyCont = document.getElementById('lesson-history-container');
    const timelineList = document.getElementById('history-timeline-list');
    const chartCard = document.getElementById('history-chart-card');
    const chartWrapper = document.getElementById('history-chart-wrapper');
    const paceBadge = document.getElementById('history-pace-stat');

    if (!historyCont || !timelineList) return;
    timelineList.innerHTML = '';

    const student = students.find(s => s.id === currentStudentId);
    if (!student) return;

    const sessions = student.lessonHistory || [];

    if (sessions.length === 0) {
        if (chartCard) chartCard.style.display = 'none';
        timelineList.innerHTML = `
            <div style="text-align: center; padding: 50px 20px; color: var(--text-muted); background: #f8fafc; border-radius: 12px; border: 1px dashed var(--border);">
                <div style="font-size: 28px; margin-bottom: 8px;">📅</div>
                <b>Журнал занятий пока пуст.</b><br>
                Проведите урок, отметьте попытки ученика и нажмите кнопку «💾 Сохранить статистику в профиль».
            </div>
        `;
        return;
    }

    const chronological = [...sessions].reverse();
    const dataPoints = chronological.map(s => s.ScoreAfter ?? s.scoreAfter ?? 0).filter(score => score > 0);

    if (dataPoints.length >= 2 && chartCard && chartWrapper && paceBadge) {
        chartCard.style.display = 'block';

        const firstScore = dataPoints[0];
        const lastScore = dataPoints[dataPoints.length - 1];
        const totalGain = lastScore - firstScore;
        const avgGainPerLesson = (totalGain / (dataPoints.length - 1)).toFixed(1);

        if (avgGainPerLesson > 0) {
            paceBadge.innerText = `Темп: +${avgGainPerLesson} б./урок`;
            paceBadge.style.background = '#dcfce7';
            paceBadge.style.color = '#15803d';
        } else if (avgGainPerLesson < 0) {
            paceBadge.innerText = `Темп: ${avgGainPerLesson} б./урок`;
            paceBadge.style.background = '#fee2e2';
            paceBadge.style.color = '#b91c1c';
        } else {
            paceBadge.innerText = `Темп: стабильный`;
            paceBadge.style.background = '#f1f5f9';
            paceBadge.style.color = '#64748b';
        }

        const width = 600;
        const height = 150;
        const padX = 35;
        const padY = 20;

        const maxScore = 100;
        const minScore = Math.max(0, Math.min(...dataPoints) - 10);

        const getX = (idx) => padX + (idx / (dataPoints.length - 1)) * (width - padX * 2);
        const getY = (val) => height - padY - ((val - minScore) / (maxScore - minScore)) * (height - padY * 2);

        const pointsSvg = dataPoints.map((val, idx) => `${getX(idx)},${getY(val)}`).join(' ');
        const firstX = getX(0);
        const lastX = getX(dataPoints.length - 1);
        const bottomY = height - padY;
        const areaPoints = `${firstX},${bottomY} ${pointsSvg} ${lastX},${bottomY}`;

        let svgHtml = `
            <svg viewBox="0 0 ${width} ${height}" class="history-chart-svg" preserveAspectRatio="none">
                <defs>
                    <linearGradient id="chartGradient" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stop-color="var(--primary)" stop-opacity="0.35"/>
                        <stop offset="100%" stop-color="var(--primary)" stop-opacity="0.0"/>
                    </linearGradient>
                </defs>

                <line x1="${padX}" y1="${getY(40)}" x2="${width - padX}" y2="${getY(40)}" class="chart-grid-line"/>
                <text x="${padX - 8}" y="${getY(40) + 3}" class="chart-axis-text" text-anchor="end">40</text>

                <line x1="${padX}" y1="${getY(70)}" x2="${width - padX}" y2="${getY(70)}" class="chart-grid-line"/>
                <text x="${padX - 8}" y="${getY(70) + 3}" class="chart-axis-text" text-anchor="end">70</text>

                <line x1="${padX}" y1="${getY(100)}" x2="${width - padX}" y2="${getY(100)}" class="chart-grid-line"/>
                <text x="${padX - 8}" y="${getY(100) + 3}" class="chart-axis-text" text-anchor="end">100</text>

                <polygon points="${areaPoints}" class="chart-area-fill"/>
                <polyline points="${pointsSvg}" class="chart-trend-line"/>
        `;

        chronological.forEach((s, idx) => {
            const score = s.ScoreAfter ?? s.scoreAfter ?? 0;
            if (score <= 0) return;

            const cx = getX(idx);
            const cy = getY(score);
            const d = new Date(s.Date || s.date);
            const shortDate = d.toLocaleDateString('ru-RU', { day: '2-digit', month: '2-digit' });

            svgHtml += `
                <circle cx="${cx}" cy="${cy}" r="4" class="chart-data-point">
                    <title>Урок ${shortDate}: ${score} баллов (решено: ${s.SolvedCount || s.solvedCount}/${s.TotalTasks || s.totalTasks})</title>
                </circle>
                <text x="${cx}" y="${cy - 8}" class="chart-axis-text" text-anchor="middle" font-weight="700" fill="var(--primary)">${score}</text>
                <text x="${cx}" y="${height - 4}" class="chart-axis-text" text-anchor="middle">${shortDate}</text>
            `;
        });

        svgHtml += `</svg>`;
        chartWrapper.innerHTML = svgHtml;
    } else if (chartCard) {
        chartCard.style.display = 'none';
    }

    const timeline = document.createElement('div');
    timeline.className = 'lesson-timeline';

    sessions.forEach(s => {
        const d = new Date(s.Date || s.date);
        const dateStr = d.toLocaleDateString('ru-RU', { day: '2-digit', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit' });

        const total = s.TotalTasks || s.totalTasks || 0;
        const solved = s.SolvedCount || s.solvedCount || 0;
        const gaveUp = s.GaveUpCount || s.gaveUpCount || 0;
        const topics = s.TopicsCovered || s.topicsCovered || [];

        const scoreBefore = s.ScoreBefore ?? s.scoreBefore ?? 0;
        const scoreAfter = s.ScoreAfter ?? s.scoreAfter ?? 0;
        const delta = scoreAfter - scoreBefore;

        let deltaHtml = '';
        if (scoreBefore > 0 || scoreAfter > 0) {
            deltaHtml = `
                <div class="lesson-score-delta">
                    <span>ЦТ: ${scoreBefore} ➔ ${scoreAfter} б.</span>
                    <span class="${delta > 0 ? 'delta-plus' : 'delta-neutral'}">(${delta > 0 ? '+' : ''}${delta})</span>
                </div>
            `;
        }

        const pct = total > 0 ? Math.round((solved / total) * 100) : 0;
        let pctColor = 'var(--success)';
        if (pct < 50) pctColor = 'var(--danger)';
        else if (pct < 80) pctColor = 'var(--warning)';

        const card = document.createElement('div');
        card.className = 'lesson-card';

        card.innerHTML = `
            <div class="lesson-card-header">
                <div style="display: flex; align-items: center; gap: 10px;">
                    <span class="lesson-badge-type" style="background: #eff6ff; color: var(--primary);">
                        ${escapeHtml(s.SessionType || s.sessionType || 'Урок')}
                    </span>
                    <span style="font-size: 13px; font-weight: 600; color: var(--text-main);">📅 ${dateStr}</span>
                </div>
                ${deltaHtml}
            </div>

            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 8px;">
                <div style="font-size: 13px;">
                    Решено верно: <b style="color: ${pctColor}">${solved} из ${total}</b> (${pct}%)
                    ${gaveUp > 0 ? `<span style="color: var(--danger); font-size: 12px; margin-left: 6px;">(Сдался: ${gaveUp})</span>` : ''}
                </div>
            </div>

            <div style="font-size: 12px; color: var(--text-muted); line-height: 1.4;">
                <b>Темы занятия:</b> ${topics.length > 0 ? topics.map(t => escapeHtml(t)).join(', ') : 'Общие задачи'}
            </div>
        `;

        timeline.appendChild(card);
    });

    timelineList.appendChild(timeline);
}