
import { watch, onMounted, onUnmounted } from "vue";
import { useAuthStore } from "stores/auth";
import { usePermissionStore } from "stores/permissions";
import { LocalStorage } from "quasar";
import { useRouter } from "vue-router";
import { subscribeAuthEvents } from "src/utils/authSync";

const TIMEOUT = 10 * 60 * 1000;
const LAST_ACTIVITY_KEY = "lastUserActivity";
const REDIRECT_AFTER_LOGIN_KEY = "redirectAfterLogin";

export function useIdleTimeout() {
  const authStore = useAuthStore();
  const permissionStore = usePermissionStore();
  const router = useRouter();

  let timer = null;
  let activityThrottle = null;
  let logoutInProgress = false;
  let unsubscribeAuthEvents = null;

  // Keep cross-tab events in order.
  let syncQueue = Promise.resolve();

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

  const logoutUser = ({ broadcast = true } = {}) => {
    if (logoutInProgress) return;

    logoutInProgress = true;

    // Save current route before automatic or remote logout.
    const currentUrl = router.currentRoute.value.fullPath;

    if (
      currentUrl !== "/auth/login" &&
      !currentUrl.startsWith("/auth/")
    ) {
      LocalStorage.set(REDIRECT_AFTER_LOGIN_KEY, currentUrl);
    }

    clearTimers();

    LocalStorage.remove(LAST_ACTIVITY_KEY);

    // Do not broadcast again when logout came from another tab.
    authStore.logout({ broadcast });

    const redirectUrl = LocalStorage.getItem(
      REDIRECT_AFTER_LOGIN_KEY
    );

    const loginRoute = router.resolve({
      path: "/auth/login",
      query: redirectUrl ? { redirect: redirectUrl } : {}
    });

    // Reload to close any open dialogs, menus and popups.
    window.location.replace(loginRoute.href);
  };

  const scheduleLogout = remainingTime => {
    clearTimeout(timer);

    timer = setTimeout(
      () => logoutUser(),
      remainingTime
    );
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

  // Handle authentication events received from other tabs.
  const processCrossTabEvent = async message => {
    if (!message?.type) return;

    if (message.type === "LOGOUT") {
      logoutUser({ broadcast: false });
      return;
    }

    if (message.type === "LOGIN") {
      try {
        const token = LocalStorage.getItem("token");

        if (!token) {
          console.warn("[AUTH SYNC] Login token not found.");
          return;
        }

        authStore.setToken(token);

        const restored = await authStore.getUserByToken(token);

        if (!restored) {
          console.warn("[AUTH SYNC] Session restoration failed.");
          return;
        }

        permissionStore.reset();
        await permissionStore.load(true);

        logoutInProgress = false;

        // Navigate only when this tab is currently on login.
        const currentPath = router.currentRoute.value.path;

        if (currentPath === "/auth" || currentPath === "/auth/login") {
          const redirectPath =
            router.currentRoute.value.query.redirect;

          const destination =
            typeof redirectPath === "string" &&
            redirectPath.startsWith("/") &&
            !redirectPath.startsWith("//") &&
            !redirectPath.includes("\\")
              ? redirectPath
              : authStore.user?.siteLandingPageLink || "/";

          await router.replace(destination);
        }

        checkSessionTimeout();
      } catch (error) {
        console.error("[AUTH SYNC] Login restoration failed:", error);
      }

      return;
    }

    if (message.type === "SITE_CHANGED") {
      try {
        const token = LocalStorage.getItem("token");
        const user = LocalStorage.getItem("user");

        if (!token || !user) {
          console.error("[SITE SYNC] Token or user missing.");
          return;
        }

        // Update authentication state.
        authStore.setToken(token);
        authStore.setUserInfo(user);

        // Clear permissions belonging to the previous site.
        permissionStore.reset();

        // Fetch permissions for the newly selected site.
        await permissionStore.load(true);

        if (permissionStore.loadFailed) {
          console.error("[SITE SYNC] Permission loading failed.");
          return;
        }

        checkSessionTimeout();

        // Reload the current page so its site-dependent API calls
        // execute again using the newly selected site.
        window.location.reload();

      } catch (error) {
        console.error("[SITE SYNC] Synchronization failed:", error);
      }

      return;
    }
  };

  // Queue events so a quick LOGIN followed by SITE_CHANGED
  // cannot cause overlapping restoration operations.
  const handleCrossTabEvent = message => {
    syncQueue = syncQueue
      .then(() => processCrossTabEvent(message))
      .catch(error => {
        console.error("[AUTH SYNC] Event processing error:", error);
      });
  };

  const handleStorageChange = event => {
    if (event.key === "token" && !event.newValue) {
      logoutUser({ broadcast: false });
      return;
    }

    if (event.key === LAST_ACTIVITY_KEY) {
      checkSessionTimeout();
    }
  };

  watch(
    () => authStore.loggedIn,
    loggedIn => {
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

    // Subscribe to LOGIN, LOGOUT and SITE_CHANGED.
    unsubscribeAuthEvents = subscribeAuthEvents(
      handleCrossTabEvent
    );
  });

  onUnmounted(() => {
    clearTimers();

    events.forEach(event => {
      window.removeEventListener(event, handleActivity);
    });

    window.removeEventListener("storage", handleStorageChange);

    if (unsubscribeAuthEvents) {
      unsubscribeAuthEvents();
      unsubscribeAuthEvents = null;
    }
  });

  return {
    resetTimer,
    logoutUser
  };
}
