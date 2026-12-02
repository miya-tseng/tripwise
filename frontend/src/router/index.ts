import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '@/views/HomeView.vue'
import { installAuth, LOGIN_ROUTE } from './auth'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/login',
      name: LOGIN_ROUTE,
      component: () => import('@/views/LoginView.vue'),
      props: (route) => ({ returnUrl: route.query.returnUrl, failure: route.query.error }),
    },
    {
      path: '/forgot-password',
      name: 'forgot-password',
      component: () => import('@/views/ForgotPasswordView.vue'),
      meta: { guest: true },
    },
    {
      path: '/reset-password',
      name: 'reset-password',
      component: () => import('@/views/ResetPasswordView.vue'),
      props: (route) => ({ user: route.query.user, token: route.query.token }),
      meta: { guest: true },
    },
    {
      path: '/join/:token',
      name: 'join',
      component: () => import('@/views/JoinTripView.vue'),
      props: true,
    },
    {
      path: '/',
      name: 'home',
      component: HomeView,
      props: (route) => ({ create: route.query.new }),
    },
    {
      path: '/trips',
      name: 'all-trips',
      component: () => import('@/views/AllTripsView.vue'),
    },
    {
      path: '/trips/:id',
      name: 'trip-schedule',
      component: () => import('@/views/TripScheduleView.vue'),
      props: (route) => ({ id: route.params.id, day: route.query.day, view: route.query.view }),
    },
    {
      path: '/trips/:id/overview',
      name: 'trip-overview',
      component: () => import('@/views/TripOverviewView.vue'),
      props: true,
    },
    {
      path: '/trips/:id/checklist',
      name: 'trip-checklist',
      component: () => import('@/views/TripChecklistView.vue'),
      props: true,
    },
  ],
})

installAuth(router)

export default router
