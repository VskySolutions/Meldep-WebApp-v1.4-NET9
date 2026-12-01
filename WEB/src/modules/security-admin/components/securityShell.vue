<template>
  <q-page padding>
    <q-card flat bordered>
      <q-card-section class="card-header with-tools">
        <q-breadcrumbs class="text-brown text-weight-bold text-h3">
          <template #separator>
            <q-icon size="1.5em" name="o_chevron_right" color="primary" />
          </template>
          <q-breadcrumbs-el label="Settings" to="/settings" />
          <q-breadcrumbs-el v-if="siteId" :label="`Sites : ${siteName}`" clickable to="/sites" />
          <q-breadcrumbs-el label="Security Administration" :to="title ? { path: '/security-admin', state } : undefined" />
          <q-breadcrumbs-el v-if="title" :label="title" />
        </q-breadcrumbs>
      </q-card-section>
      <q-separator />
      <q-tabs dense no-caps align="left" active-color="primary" indicator-color="primary" class="text-grey-8" outside-arrows mobile-arrows>
        <q-route-tab v-for="tab in tabs" :key="tab.path" :to="tab.to" :label="tab.label" :icon="tab.icon" exact />
      </q-tabs>
      <q-separator />
      <slot />
    </q-card>
  </q-page>
</template>

<script setup>
import useSecuritySite from "../utils/useSecuritySite";

defineProps({
  title: { type: String, default: "" }
});

// The selected site (from the Sites list) is carried on every tab, so all pages manage the same site.
const { siteId, siteName, state } = useSecuritySite();

const tabs = [
  { path: "/security-admin", label: "Overview", icon: "o_shield" },
  { path: "/security-admin/users", label: "Users", icon: "o_person" },
  { path: "/security-admin/roles", label: "Roles", icon: "o_badge" },
  { path: "/security-admin/groups", label: "Groups", icon: "o_groups" },
  { path: "/security-admin/permissions", label: "Permissions", icon: "o_tune" },
  // { path: "/security-admin/site-access", label: "Site Access", icon: "o_domain" },
  { path: "/security-admin/effective", label: "Effective Permissions", icon: "o_verified_user" },
  { path: "/security-admin/audit", label: "Audit Log", icon: "o_history" }
].map(tab => ({ ...tab, to: { path: tab.path, state } }));
</script>
