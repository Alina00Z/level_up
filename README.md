# Level Up

![.NET](https://img.shields.io/badge/.NET-10-purple)
![Vue](https://img.shields.io/badge/Vue-3-green)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-blue)
![SignalR](https://img.shields.io/badge/SignalR-real--time-orange)

Full-stack образовательная платформа с системой прогресса

Проект направлен на создание единой платформы для учеников и преподавателей,
объединяющей управление курсами, учебным прогрессом и игровыми механиками.

## Возможности системы

### Для ученика:
- просмотр курсов и учебных материалов
- просмотр тем и уроков
- отслеживание прогресса обучения
- получение опыта (XP) и повышение уровня
- получение достижений
- выполнение домашних заданий
- общение в чате.

### Для преподавателя:
- создание и управление курсам
- управление группами учеников. Полный цикл введения групп, от набора нет, начало набора до законченная, отменненная
- добавление учебных материалов
- создание домашних заданий
- контроль посещаемости и прогресса учеников.
- создание достижений и назначение ученикам
- общение в чате

## Основной функционал 

### Аутентификация и роли

- регистрация и авторизация пользователей
- JWT-аутентификация
- разграничение доступа между учеником и преподавателем.

### Управление обучением

- курсы
- группы
- учебные темы
- расписание занятий
- домашние задания.

### Геймификация

- система опыта (XP)
- уровни пользователей
- достижения
- история начисления баллов
- визуализация прогресса обучения.

### Коммуникация

- чат между пользователями
- обмен сообщениями в реальном времени через SignalR.


## Архитектура проекта

Frontend (Vue) - HTTP / SignalR - Backend (ASP.NET Core Web API) - PostgreSQL Database

## Технологии

### Frontend

- Vue 3
- Vue Router
- Vite
- Axios
- JavaScript
- CSS

### Backend

- C# 
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- JWT Authentication
- SignalR

### Инструменты

- Git
- Swagger
- VS Code

## Структура базы данных

Основные сущности:

- Student
- Teacher
- Course
- CourseTeacher
- Group
- GroupStudent
- Session
- Attendance
- CourseTopic
- HomeworkAssignment
- HomeworkSubmission
- Achievement
- StudentAchievement
- StudentPointTransaction
- StudentTopicProgress

## Скриншоты

### Главная публичная страница

![Main Page](screenshots/main-page.png)

### Чат

![Main Page](screenshots/chat-page.png)

### Преподаватель

#### Страница групп 

![Main Page](screenshots/teacher-groups-page.png)

#### Страница курсов

![Main Page](screenshots/teacher-courses-page.png)

#### Создание курсов

![Main Page](screenshots/teacher-course-create-page.png)

#### Страница достижения

![Main Page](screenshots/teacher-achievements-page.png)

#### Таблица лидеров

![Main Page](screenshots/teacher-leaderboard-page.png)

### Ученик

#### Главная страница ученика

![Main Page](screenshots/student-dashboard.png)

#### Календарь

![Main Page](screenshots/student-calendar-page.png)

#### Страница курсов

![Main Page](screenshots/student-courses-page.png)

#### Страница курса

![Main Page](screenshots/student-course-page.png)

#### История активности

![Main Page](screenshots/student-history-page.png)

## Запуск проекта

### Backend

```bash
cd backend
dotnet restore
```
Настроить подключение к базе данных в:
```bash
appsettings.json
```

Применить миграции:
```bash
dotnet ef database update
```

Запустить сервер:
```bash
dotnet run
```

### Frontend

```bash
cd frontend
npm install
npm run dev
```