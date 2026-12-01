import { useRouter } from "vue-router";

// The site whose security is being managed. The Sites list ("Manage User Permissions") opens the
// security pages with { siteId, siteName } in the router state, and every link between the pages
// carries it on. With no site chosen, siteId is null and the API works on the user's active site.
export default function useSecuritySite () {
  const router = useRouter();

  const siteId = history.state?.siteId || null;
  const siteName = history.state?.siteName || "";
  const state = { siteId, siteName };

  // Same as router.push, keeping the chosen site.
  function navigate (to) {
    const location = typeof to === "string" ? { path: to } : to;
    return router.push({ ...location, state: { ...state, ...(location.state || {}) } });
  }

  return { siteId, siteName, state, navigate };
}
