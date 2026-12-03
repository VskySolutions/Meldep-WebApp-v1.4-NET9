
import { watch, onMounted, onUnmounted } from "vue";
import { useAuthStore } from "stores/auth";
import { LocalStorage } from "quasar";
import { useRouter } from "vue-router";

const TIMEOUT = 10 * 60 * 1000;
const LAST_ACTIVITY_KEY = "lastUserActivity";
const REDIRECT_AFTER_LOGIN_KEY = "redirectAfterLogin";

export function useIdleTimeout() {
  const authStore = useAuthStore();
  const router = useRouter();

  let timer = null;
  let activityThrottle = null;
  let logoutInProgress = false;

  const events = [
    "mousemove",
    "mousedown",
    "keydown",
    "scroll",
    "touchstart",
    "click"
  ];

  const clearTimers = () => {
    clearTimeout(timer);
    clearTimeout(activityThrottle);
    timer = null;
    activityThrottle = null;
  };

  const logoutUser = () => {
    if (logoutInProgress) return;

    logoutInProgress = true;

    // Save current route before automatic logout
    const currentUrl = router.currentRoute.value.fullPath;

    if (currentUrl !== "/auth/login" && !currentUrl.startsWith("/auth/")) {
      LocalStorage.set(REDIRECT_AFTER_LOGIN_KEY, currentUrl);
    }

    // Stop inactivity timers
    clearTimers();

    // Remove last activity information
    LocalStorage.remove(LAST_ACTIVITY_KEY);

    // Clear authentication and user session
    authStore.logout();

    // Prepare login URL with redirect information
    const redirectUrl = LocalStorage.getItem(REDIRECT_AFTER_LOGIN_KEY);

    const loginRoute = router.resolve({
      path: "/auth/login",
      query: redirectUrl ? { redirect: redirectUrl } : {}
    });

    // Fully reload the application.
    // This destroys all previously opened dialogs, menus and popups.
    window.location.replace(loginRoute.href);
  };

  const scheduleLogout = (remainingTime) => {
    clearTimeout(timer);
    timer = setTimeout(logoutUser, remainingTime);
  };

  const resetTimer = () => {
    if (!authStore.loggedIn || logoutInProgress) return;

    LocalStorage.set(LAST_ACTIVITY_KEY, Date.now());
    scheduleLogout(TIMEOUT);
  };

  const checkSessionTimeout = () => {
    if (!authStore.loggedIn || logoutInProgress) return;

    const lastActivity = Number(
      LocalStorage.getItem(LAST_ACTIVITY_KEY)
    );

    if (!lastActivity || !Number.isFinite(lastActivity)) {
      resetTimer();
      return;
    }

    const elapsed = Date.now() - lastActivity;

    if (elapsed >= TIMEOUT) {
      logoutUser();
      return;
    }

    scheduleLogout(TIMEOUT - elapsed);
  };

  const handleActivity = () => {
    if (activityThrottle || logoutInProgress) return;

    activityThrottle = setTimeout(() => {
      activityThrottle = null;
      resetTimer();
    }, 1000);
  };

  const handleStorageChange = (event) => {
    if (event.key === "token" && !event.newValue) {
      logoutUser();
      return;
    }

    if (event.key === LAST_ACTIVITY_KEY) {
      checkSessionTimeout();
    }
  };

  watch(
    () => authStore.loggedIn,
    (loggedIn) => {
      if (loggedIn) {
        logoutInProgress = false;
        checkSessionTimeout();
      } else {
        clearTimers();
      }
    }
  );

  onMounted(() => {
    if (authStore.loggedIn) {
      checkSessionTimeout();
    }

    events.forEach(event => {
      window.addEventListener(event, handleActivity);
    });

    window.addEventListener("storage", handleStorageChange);
  });

  onUnmounted(() => {
    clearTimers();

    events.forEach(event => {
      window.removeEventListener(event, handleActivity);
    });

    window.removeEventListener("storage", handleStorageChange);
  });

  return {
    resetTimer,
    logoutUser
  };
}
