import axios from 'axios';

const API_URL = '/api';

const api = axios.create({
    baseURL: API_URL,
});

api.interceptors.request.use((config) => {
    const token = localStorage.getItem('token');
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
});

export interface Todo {
    id: number;
    title: string;
    description: string;
    status: string;
    assignedTo: string;
    createdAt: string;
}

export const getTasks = async () => {
    const res = await api.get<Todo[]>('/tasks');
    return res.data;
};

export const createTask = async (task: { title: string; description: string; assignedTo: string }) => {
    const res = await api.post('/tasks', task);
    return res.data;
};

export const updateTaskStatus = async (id: number, status: string) => {
    const res = await api.put(`/tasks/${id}/status?status=${status}`);
    return res.data;
};

export const exportTasksJson = async () => {
    window.open(`${API_URL.replace('/api', '')}/faas/export/json`, '_blank');
};

export const exportTasksCsv = async () => {
    window.open(`${API_URL.replace('/api', '')}/faas/export/csv`, '_blank');
};

export const getStats = async () => {
    const res = await axios.get(`${API_URL.replace('/api', '')}/faas/stats`);
    return res.data;
};
