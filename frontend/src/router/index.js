import { createRouter, createWebHistory } from 'vue-router'
import { getCurrentUser } from '../api/authApi'

const routes = [
  {
    path: '/',
    name: 'home',
    component: () => import('../pages/public/HomePage.vue'),
  },
  {
    path: '/login',
    name: 'login',
    component: () => import('../pages/auth/LoginPage.vue'),
  },
  {
    path: '/register',
    name: 'register',
    component: () => import('../pages/auth/RegisterPage.vue'),
  },
  {
    path: '/courses/:id',
    name: 'public-course',
    component: () => import('../pages/public/PublicCoursePage.vue'),
  },
  {
    path: '/teacher',
    component: () => import('../components/teacher/TeacherLayout.vue'),
    meta: { role: 'Teacher' },
    children: [
      {
        path: '',
        redirect: '/teacher/calendar',
      },
      {
        path: 'calendar',
        name: 'teacher-calendar',
        component: () => import('../pages/teacher/TeacherCalendarPage.vue'),
      },
      {
        path: 'groups',
        name: 'teacher-groups',
        component: () => import('../pages/teacher/TeacherGroupsPage.vue'),
      },
      {
        path: 'courses',
        name: 'teacher-courses',
        component: () => import('../pages/teacher/TeacherCoursesPage.vue'),
      },
      {
        path: 'achievements',
        name: 'teacher-achievements',
        component: () => import('../pages/teacher/TeacherAchievementsPage.vue'),
      },
      {
        path: 'courses/create',
        name: 'teacher-course-create',
        component: () => import('../pages/teacher/CourseCreatePage.vue'),
      },
      {
        path: 'courses/:id',
        name: 'teacher-course',
        component: () => import('../pages/teacher/TeacherCoursePage.vue'),
      },
      {
        path: 'courses/:id/edit',
        name: 'teacher-course-edit',
        component: () => import('../pages/teacher/CourseEditPage.vue'),
      },
      {
        path: 'groups/create',
        name: 'teacher-group-create',
        component: () => import('../pages/teacher/GroupCreatePage.vue'),
      },
      {
        path: 'groups/:id',
        name: 'teacher-group',
        component: () => import('../pages/teacher/GroupPage.vue'),
      },
      {
        path: 'groups/:id/edit',
        name: 'teacher-group-edit',
        component: () => import('../pages/teacher/GroupEditPage.vue'),
      },
      {
        path: 'sessions/:id',
        name: 'teacher-session',
        component: () => import('../pages/teacher/SessionPage.vue'),
      },
    ],
  },
  {
    path: '/student',
    component: () => import('../components/student/StudentLayout.vue'),
    meta: { role: 'Student' },
    children: [
      {
        path: '',
        name: 'student-dashboard',
        component: () => import('../pages/student/StudentDashboardPage.vue'),
      },
      {
        path: 'calendar',
        name: 'student-calendar',
        component: () => import('../pages/student/StudentCalendarPage.vue'),
      },
      {
        path: 'courses',
        name: 'student-courses',
        component: () => import('../pages/student/StudentCoursesPage.vue'),
      },
      {
        path: 'courses/:courseId',
        name: 'student-course-workspace',
        component: () => import('../pages/student/StudentCourseWorkspacePage.vue'),
      },
      {
        path: 'homework',
        name: 'student-homework',
        component: () => import('../pages/student/StudentHomeworkPage.vue'),
      },
      {
        path: 'groups',
        name: 'student-groups',
        component: () => import('../pages/student/StudentGroupsPage.vue'),
      },
      {
        path: 'activity',
        name: 'student-activity',
        component: () => import('../pages/student/StudentActivityPage.vue'),
      },
    ],
  },

  // БЫЛО: path: "/chat/:groupHwId" или "/chat/:homeworkGroupId"
  // СТАЛО:
  {
    path: "/chat/:homeworkId/:groupId",
    name: "Chat",
    component: () => import("@/pages/ChatPage.vue")
  }



]

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
})

router.beforeEach((to) => {
  const requiredRole = to.meta.role

  if (!requiredRole) {
    return true
  }

  const currentUser = getCurrentUser()

  if (!currentUser?.token) {
    return {
      path: '/login',
      query: { redirect: to.fullPath },
    }
  }

  if (currentUser.role !== requiredRole) {
    return currentUser.role === 'Teacher' ? '/teacher/calendar' : '/student'
  }

  return true
})

export default router
