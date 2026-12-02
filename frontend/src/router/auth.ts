import {
  START_LOCATION,
  type RouteLocationNormalized,
  type RouteLocationRaw,
  type Router,
} from 'vue-router'
import { onUnauthorized } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import { safeReturnUrl } from '@/utils/navigation'

export const LOGIN_ROUTE = 'login'

export function loginRoute(returnUrl: string): RouteLocationRaw {
  return returnUrl === '/' ? { name: LOGIN_ROUTE } : { name: LOGIN_ROUTE, query: { returnUrl } }
}

export async function authGuard(to: RouteLocationNormalized): Promise<true | RouteLocationRaw> {
  const auth = useAuthStore()
  await auth.load()

  if (to.meta.guest) {
    return true
  }

  if (to.name === LOGIN_ROUTE) {
    return auth.signedIn ? (safeReturnUrl(to.query.returnUrl) ?? { name: 'home' }) : true
  }

  return auth.signedIn ? true : loginRoute(to.fullPath)
}

export function installAuth(router: Router): void {
  router.beforeEach(authGuard)

  onUnauthorized(() => {
    useAuthStore().markSignedOut()
    const current = router.currentRoute.value

    if (current !== START_LOCATION && current.name !== LOGIN_ROUTE && !current.meta.guest) {
      void router.push(loginRoute(current.fullPath))
    }
  })
}
