const ApiService = {
    getToken() {
        return localStorage.getItem('tutor_auth_token') || '';
    },

    setToken(token) {
        localStorage.setItem('tutor_auth_token', token);
    },

    clearToken() {
        localStorage.removeItem('tutor_auth_token');
    },

    getHeaders() {
        return {
            'Content-Type': 'application/json',
            'Accept': 'application/json',
            'X-Tutor-Token': this.getToken()
        };
    },

    async login(password) {
        const resp = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ Password: password })
        });
        if (resp.ok) {
            const data = await resp.json();
            this.setToken(data.Token);
            return true;
        }
        return false;
    },

    async getStudents() {
        try {
            const resp = await fetch('/api/students', { headers: this.getHeaders() });
            if (resp.status === 401) {
                this.handleUnauthorized();
                return [];
            }
            if (resp.ok) {
                const data = await resp.json();
                localStorage.setItem('tutor_students_backup', JSON.stringify(data));
                return data;
            }
        } catch (e) {
            console.warn("Сбой сети, читаем локальный кэш:", e);
        }
        const cached = localStorage.getItem('tutor_students_backup');
        return cached ? JSON.parse(cached) : [];
    },

    async createStudent(studentData) {
        const resp = await fetch('/api/students', {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(studentData)
        });
        if (resp.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!resp.ok) throw new Error("Ошибка создания ученика на сервере.");
        return await resp.json();
    },

    async updateStudent(student) {
        const resp = await fetch(`/api/students/${student.id}`, {
            method: 'PUT',
            headers: this.getHeaders(),
            body: JSON.stringify(student)
        });
        if (resp.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!resp.ok) throw new Error("Ошибка сохранения профиля на сервере.");
        return await resp.json();
    },

    async deleteStudent(studentId) {
        const resp = await fetch(`/api/students/${studentId}`, {
            method: 'DELETE',
            headers: this.getHeaders()
        });
        if (resp.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!resp.ok) throw new Error("Ошибка удаления ученика на сервере.");
        return await resp.json();
    },

    async saveTaskSessionResults(studentId, submissionItems) {
        const response = await fetch(`/api/students/${studentId}/task-results`, {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(submissionItems)
        });
        if (response.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!response.ok) throw new Error("Сервер вернул ошибку при сохранении сессии.");
        return await response.json();
    },

    async saveMistakesRetry(studentId, updateItems) {
        const response = await fetch(`/api/students/${studentId}/attempts`, {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(updateItems)
        });
        if (response.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!response.ok) throw new Error("Сервер вернул ошибку при обновлении попыток.");
        return await response.json();
    },

    async testAiProviders() {
        const response = await fetch('/api/ai/test', {
            method: 'GET',
            headers: this.getHeaders()
        });
        if (response.status === 401) {
            this.handleUnauthorized();
            throw new Error("Требуется авторизация.");
        }
        const data = await response.json();
        if (!response.ok) throw new Error(data.Message || data.Error || "Не удалось проверить AI-провайдеры.");
        return data;
    },

    async startAiGeneration(payload) {
        const response = await fetch('/api/ai/generate', {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(payload)
        });

        if (response.status === 401) {
            this.handleUnauthorized();
            throw new Error("Сессия истекла. Войдите снова.");
        }

        let data = null;
        try {
            data = await response.json();
        } catch (e) {
            const rawText = await response.text().catch(() => "");
            throw new Error(`Сервер вернул не JSON (HTTP ${response.status}): ${rawText.substring(0, 150)}`);
        }

        if (!response.ok) {
            const serverMsg = data ? (data.ExceptionMessage || data.error || data.Message || JSON.stringify(data)) : `HTTP ${response.status}`;
            throw new Error(`Ошибка сервера (${response.status}): ${serverMsg}`);
        }

        return data;
    },

    async assignHomework(studentId, tasks) {
        const response = await fetch(`/api/students/${studentId}/homework`, {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(tasks)
        });
        if (response.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!response.ok) throw new Error("Сервер вернул ошибку при сохранении ДЗ.");
        return await response.json();
    },

    async checkHomework(studentId, checkItems) {
        const response = await fetch(`/api/students/${studentId}/homework/check`, {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(checkItems)
        });
        if (response.status === 401) { this.handleUnauthorized(); throw new Error("Требуется авторизация."); }
        if (!response.ok) throw new Error("Сервер вернул ошибку при проверке ДЗ.");
        return await response.json();
    },

    async startSolveCustomTasks(payload) {
        const response = await fetch('/api/ai/solve-custom', {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(payload)
        });

        if (response.status === 401) {
            this.handleUnauthorized();
            throw new Error("Сессия истекла. Войдите снова.");
        }

        let data = null;
        try {
            data = await response.json();
        } catch (e) {
            const rawText = await response.text().catch(() => "");
            throw new Error(`Сервер вернул не JSON (HTTP ${response.status}): ${rawText.substring(0, 150)}`);
        }

        if (!response.ok) {
            const serverMsg = data ? (data.ExceptionMessage || data.error || data.Message || JSON.stringify(data)) : `HTTP ${response.status}`;
            throw new Error(`Ошибка сервера (${response.status}): ${serverMsg}`);
        }

        return data;
    },

    async getTopics(grade = null, subject = null) {
        let url = '/api/topics';
        const params = [];
        if (grade !== null && grade !== undefined) params.push(`grade=${encodeURIComponent(grade)}`);
        if (subject) params.push(`subject=${encodeURIComponent(subject)}`);
        if (params.length > 0) url += '?' + params.join('&');

        try {
            const resp = await fetch(url, { headers: this.getHeaders() });
            if (resp.status === 401) {
                this.handleUnauthorized();
                return [];
            }
            if (resp.ok) {
                return await resp.json();
            }
        } catch (e) {
            console.error("Ошибка загрузки каталога тем:", e);
        }
        return [];
    },

    async getStudentAssessment(studentId) {
        try {
            const resp = await fetch(`/api/students/${studentId}/assessment`, { headers: this.getHeaders() });
            if (resp.status === 401) {
                this.handleUnauthorized();
                return null;
            }
            if (resp.ok) {
                return await resp.json();
            }
        } catch (e) {
            console.error("Ошибка загрузки аналитики ученика:", e);
        }
        return null;
    },

    async logout() {
        try {
            await fetch('/api/auth/logout', {
                method: 'POST',
                headers: this.getHeaders()
            });
        } catch (e) {
            console.warn("Ошибка при обращении к серверу для логаута:", e);
        } finally {
            this.clearToken();
            localStorage.removeItem('tutor_students_backup');
            sessionStorage.removeItem('active_generation_job_id');
            location.reload();
        }
    },

    async exportBackup() {
        const res = await fetch('/api/backup/export', {
            method: 'GET',
            headers: this.getHeaders()
        });
        if (!res.ok) throw new Error("Сбой экспорта базы");
        return await res.json();
    },

    async importBackup(backupData) {
        const res = await fetch('/api/backup/import', {
            method: 'POST',
            headers: this.getHeaders(),
            body: JSON.stringify(backupData)
        });
        if (!res.ok) {
            const err = await res.json();
            throw new Error(err.Message || "Сбой импорта базы");
        }
        return await res.json();
    },

    async getJobStatus(jobId) {
        const resp = await fetch(`/api/ai/status/${jobId}`, { headers: this.getHeaders() });
        if (resp.status === 401) {
            this.handleUnauthorized();
            return { unauthorized: true };
        }
        if (!resp.ok) return null;
        return await resp.json();
    },

    // P1.19: Единый вызов серверного расчета квот сложности
    async getAdaptiveQuotas(studentId, total, topicId = '') {
        const url = `/api/students/${studentId}/quotas?total=${encodeURIComponent(total)}&topicId=${encodeURIComponent(topicId)}`;
        const resp = await fetch(url, { headers: this.getHeaders() });
        if (!resp.ok) return null;
        return await resp.json();
    },

    handleUnauthorized() {
        this.clearToken();
        if (typeof showLoginDialog === 'function') {
            showLoginDialog();
        }
    }
};