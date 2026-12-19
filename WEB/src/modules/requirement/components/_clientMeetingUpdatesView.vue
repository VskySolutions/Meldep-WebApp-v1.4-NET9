<template>
  <div
    class="col scroll"
    :class="{ 'q-pa-sm': props.isRequirementCenter }"
    :style="{
      overflowY: 'auto',
      flexGrow: 1,
      height: '65vh',
      display: 'flex',
      flexDirection: 'column',
      ...(props.isRequirementCenter
        ? { border: '0.5px solid #1b75ab' }
        : {})
    }"
  >
    <q-timeline color="secondary">
      <q-timeline-entry
        v-for="(note, index) in notes"
        :key="index"
        :subtitle="`${note.createdOnUtc} - ${note.user?.person?.fullName}`"
        :icon="done_all"
        :color="'primary'"
      >
        <div class="fs-14 note-row">
          <template v-if="!props.isRequirementCenter && editingNoteId === note.id && storedUser === note.user?.userName">
            <div class="relative">
              <div class="col-11">
                <q-editor
                  v-model="editingNoteValue"
                  class="full-width edit-note-editor"
                  :dense="$q.screen.lt.md"
                  :toolbar="toolbar"
                  :fonts="fonts"
                  @keyup="onKeyUpMessage('ENV')"
                  @click.capture="handleEditorLinkClick"
                />
                  <!-- @blur="(e) => handleEditorBlur(e, note)" -->
                <q-list v-if="showSuggestionsInEdit" class="suggestions mention-dropdown bg-white shadow-3 rounded-borders bordered q-pa-sm scroll">
                  <q-item v-for="(user, index) in filteredUsers" :key="index" clickable @click="addMention(user, 'ENV')">
                    <q-item-section class="text-black">{{ user.text }}</q-item-section>
                  </q-item>
                </q-list>
              </div>
              <!-- Actions -->
              <div class="flex gap-2 justify-end mt-2">
                <q-btn
                  icon="o_check"
                  color="primary"
                  round
                  dense
                  :loading="editNoteProcessing"
                  :disable="editNoteProcessing || processing"
                  flat
                  @click="sendNote(note)"
                >
                  <q-tooltip>Save</q-tooltip>
                </q-btn>
                <q-btn
                  icon="o_close"
                  color="negative"
                  round
                  dense
                  flat
                  @mousedown.prevent
                  @click="cancelEditing(note)"
                >
                  <q-tooltip>Cancel</q-tooltip>
                </q-btn>
              </div>
            </div>
          </template>
          <template v-else>
            <div
              :class="{ 'cursor-pointer': !props.isRequirementCenter && storedUser === note.user?.userName }"
              @click.capture="handleNoteClick($event, note)"
            >
              <span class="text-black note-text" v-safe-html="note.note" />
              <q-tooltip v-if="!props.isRequirementCenter && storedUser === note.user?.userName">
                Click to edit
              </q-tooltip>
            </div>
          </template>
          <!-- <q-btn
            v-if="!props.isRequirementCenter && storedUser === note.user?.userName"
            flat
            dense
            round
            color="primary"
            icon="o_more_vert"
          >
            <q-tooltip>More Options</q-tooltip>
            <q-menu auto-close>
              <q-list style="min-width: 40px">
                <q-item v-close-popup clickable>
                  <q-item-section>
                    <q-item v-ripple clickable @click="onDelete(note)">
                      <q-item-section avatar><q-icon name="o_delete_outline" color="negative" size="xs" /></q-item-section>
                      <q-item-section class="text-negative">Delete</q-item-section>
                    </q-item>
                  </q-item-section>
                </q-item>
              </q-list>
            </q-menu>
          </q-btn> -->
          <div
            v-if="!props.isRequirementCenter && storedUser === note.user?.userName"
            class="note-actions"
            @mousedown.stop
            @click.stop
          >
            <q-btn
              flat
              dense
              round
              color="primary"
              icon="o_more_vert"
              @click.stop="openMenuNoteId = openMenuNoteId === note.id ? null : note.id"
            >
              <q-tooltip>More Options</q-tooltip>
            </q-btn>

            <q-menu
            :model-value="openMenuNoteId === note.id"
            @update:model-value="val => openMenuNoteId = val ? note.id : null"
            anchor="bottom right"
            self="top right"
            :offset="[0, 0]"
            :persistent="true"
            no-focus
            no-refocus
          >
            <q-list style="min-width: 140px">
              <q-item
                clickable
                v-ripple
                @click.stop="openMenuNoteId = null; onDelete(note)"
              >
                <q-item-section avatar>
                  <q-icon
                    name="o_delete_outline"
                    color="negative"
                    size="xs"
                  />
                </q-item-section>

                <q-item-section class="text-negative">
                  Delete
                </q-item-section>
              </q-item>
            </q-list>
          </q-menu>
          </div>
        </div>
        <!-- <div v-if="note.length">
          <div
            class="note-wrapper"
          >
              <div
                class="text-black note-text"
                v-safe-html="responseLogDescription.note || ''"/>
              <q-separator v-if="showDescriptionInfo" class="q-my-sm" />
          </div>
        </div> -->
      </q-timeline-entry>
    </q-timeline>
    <div v-if="notes.length === 0">
      <h5 class="text-center text-grey">No Notes Available</h5>
    </div>
  </div>
  <!-- Footer -->
  <div  v-if="!props.isRequirementCenter" class="bg-white" style="position: sticky; bottom: 0; z-index: 10; border-top: 0px solid #ccc;">
    <div class="row items-center no-wrap">
      <div class="col-11">
        <q-editor
          v-model="newNote"
          class="q-ml-lg q-mb-sm"
          placeholder="Type your note..."
          :dense="$q.screen.lt.md"
          :toolbar="toolbar"
          :fonts="fonts"
          style="width: 92%;"
          @keyup="onKeyUpMessage('NN')"
        />
        <q-list v-if="showSuggestions" class="suggestions mention-dropdown bg-white shadow-3 rounded-borders bordered q-pa-sm scroll">
          <q-item v-for="(user, index) in filteredUsers" :key="index" clickable @click="addMention(user,'NN')">
            <q-item-section class="text-black">{{ user.text }}</q-item-section>
          </q-item>
        </q-list>
      </div>
      <div class="col-1">
        <q-btn
          icon="o_send"
          color="primary"
          round
          flat
          :loading="processing"
          :disable="!hasContent || processing || editNoteProcessing"
          @click="sendNote()"
        />
      </div>
    </div>
  </div>
</template>
<script setup>
import { ref, watch, computed, onMounted } from "vue";
import { useAuthStore } from "stores/auth";
import { notifySuccess, notifyWarning, zwConfirmDelete } from "assets/utils";
import { useConfirm } from "composables/useConfirm";
import { getEditorConfig } from "src/composables/form-inputs/useEditorSettings.js";
import { useQuasar } from "quasar";
import _ from "lodash";

import commonService from "services/common.service";
import projectService from "modules/project/projects.service";
const openMenuNoteId = ref(null)
// Props values i.e. come from query string
const props = defineProps({
  id: { type: String, default: "" },
  showDescriptionInfo: { type: Boolean, default: false },
  type: { type: String, default: "" },
  noteTypeId: { type: String, default: "" },
  noteType: { type: String, default: "" },
  isRequirementCenter: { type: Boolean, default: false },
  projectId: { type: String, default: "" },
  projectName: { type: String, default: "" },
  RequirementTitle: { type: String, default: "" }
});

// common variables
const $q = useQuasar();
const { confirm } = useConfirm();
const { fonts, toolbar } = getEditorConfig($q);
const loading = ref(true);
const processing = ref(false);
const editNoteProcessing = ref(false);
const notes = ref([]);
const projectId = props.projectId;
const authStore = useAuthStore();
const user = authStore.user;
const storedUser = user?.username;

// new notes
const newNote = ref("");
const activeNoteContext = ref({
  moduleId: props.projectId,
  type: props.type,
  noteTypeId: props.noteTypeId,
  module: props.projectName,
  sub_Module: props.RequirementTitle,
  subModuleId: props.id
});

// editing notes
const editingNoteId = ref(null);
const editingNoteValue = ref("");
const originalNoteValue = ref("");
const isCancelling = ref(false);

// Get all descriptions and change logs
const getAllRequirementNoteByTypeAndRecord = () => {
  loading.value = true;
  commonService.getAllNoteByTypeAndRecord(props.id, 'Requirement', false).then((resp) => {
    // const allowedNoteTypes = ["Client Meeting Updates"];
    const allowedNoteTypes = props.noteType;

    notes.value = _.cloneDeep(resp).filter((x) =>
      allowedNoteTypes.includes(x.noteType?.dropDownValue)
    );

  }).finally(() => {
    loading.value = false;
  });
};

//------------------------------------------------------------------------------------------------------------
// Custom functions
//------------------------------------------------------------------------------------------------------------

// editing notes
const startEditing = (notes) => {
  editingNoteId.value = notes.id;
  editingNoteValue.value = notes.note;
  originalNoteValue.value = notes.note;
  isCancelling.value = false;
};

// handleEditorBlur
const handleEditorBlur = (event, note) => {
// ignore if cancel in progress
  if (isCancelling.value) {
    return;
  }
  // If blur is because of toolbar click, ignore
  if (event.relatedTarget && event.relatedTarget.closest(".q-editor__toolbar")) {
    return;
  }
  // If no changes → exit without saving
  if (editingNoteValue.value.trim() === (originalNoteValue.value || "").trim()) {
    editingNoteId.value = null; // close edit mode
  }
  // sendNote(note);
};

const cancelEditing = (note) => {
  isCancelling.value = true; // block blur save
  editingNoteId.value = null;
  editingNoteValue.value = "";
  if (note) {
    note.note = originalNoteValue.value; // restore original text
  }
  // reset flag after tick
  setTimeout(() => (isCancelling.value = false), 0);
};

const handleNoteClick = (event, note) => {
  const link = event.target.closest?.("a");

  const isEditable =
    !props.isRequirementCenter &&
    storedUser === note.user?.userName;

  // Handle hyperlink clicks
  if (link) {
    // Non-editable note: always open in a new tab
    if (!isEditable) {
      event.preventDefault();
      event.stopPropagation();

      const href = link.getAttribute("href");

      if (href && !href.startsWith("javascript:")) {
        window.open(
          new URL(href, window.location.href).href,
          "_blank",
          "noopener,noreferrer"
        );
      }

      return;
    }

    // Editable note: first click enters edit mode
    if (editingNoteId.value !== note.id) {
      event.preventDefault();
      event.stopPropagation();
      switchEditingTo(note);
      return;
    }

    return;
  }

  // Clicking normal text on own note enters edit mode
  if (isEditable && editingNoteId.value !== note.id) {
    switchEditingTo(note);
  }
};

// Opening another note for edit while the current one has unsaved changes asks first.
const switchEditingTo = async (note) => {
  if (editingNoteId.value && editingNoteId.value !== note.id) {
    if (!(await confirmLeave("edit"))) return;
  }
  startEditing(note);
};

const handleEditorLinkClick = (event) => {
  const link = event.target.closest?.("a");

  if (!link) return;

  const href = link.getAttribute("href");

  if (!href || href.startsWith("#") || href.startsWith("javascript:")) {
    return;
  }

  event.preventDefault();
  event.stopPropagation();

  const url = new URL(href, window.location.href);

  // Always open links in a new tab
  window.open(url.href, "_blank", "noopener,noreferrer");
};

const isEditorEmpty = (html = "") => {
  return html
    .replace(/<br\s*\/?>/gi, "")
    .replace(/&nbsp;/gi, "")
    .replace(/<[^>]*>/g, "")
    .trim()
    .length === 0;
};

const hasContent = computed(() => {
  return !isEditorEmpty(newNote.value);
});

// ---- Unsaved changes ----
// An open edit whose text differs from the saved note, and/or a typed but unsent new note.
const editDirty = computed(() =>
  !!editingNoteId.value &&
  (editingNoteValue.value || "").trim() !== (originalNoteValue.value || "").trim()
);
const draftDirty = computed(() => hasContent.value);
const isDirty = computed(() => editDirty.value || draftDirty.value);
const isDirtyIn = (scope) => (scope === "edit" ? editDirty.value : isDirty.value);

const showSuggestions = ref(false);
const showSuggestionsInEdit = ref(false);
const mentionStart = ref(-1);
const filteredUsers = ref([]);

const onKeyUpMessage = (flag) => {
  const selection = window.getSelection();
  const range = selection.rangeCount > 0 ? selection.getRangeAt(0) : null;
  if (!range) return;

  const cursorPos = range.startOffset; // Get cursor position inside `q-editor`
  let textContent;
  if (flag === "ENV") {
    textContent = editingNoteValue.value.replace(/<[^>]*>/g, ""); // Remove HTML tags
  } else {
    textContent = newNote.value.replace(/<[^>]*>/g, ""); // Remove HTML tags
  }
  const lastAtPos = textContent.lastIndexOf("@", cursorPos - 1);

  // Show mention list if "@" is followed by any character
  if (lastAtPos !== -1 && cursorPos >= lastAtPos + 1) {
    mentionStart.value = lastAtPos;
    const searchTerm = textContent.slice(lastAtPos + 1, cursorPos).toLowerCase();

    // Filter user list based on search term
    filteredUsers.value = projectEmployeeList.value.filter((user) =>
      searchTerm ? user.text.toLowerCase().includes(searchTerm) : true
    );

    if (flag === "ENV") {
      showSuggestionsInEdit.value = filteredUsers.value.length > 0;
    } else {
      showSuggestions.value = filteredUsers.value.length > 0;
    }
  } else {
    if (flag === "ENV") { showSuggestionsInEdit.value = false; } else { showSuggestions.value = false; }
  }
};

const addMention = (user, flag) => {
  if (mentionStart.value === -1) return; // No active mention

  const editor = document.querySelector(".q-editor__content");
  if (!editor) return;

  const selection = window.getSelection();
  const range = selection.rangeCount > 0 ? selection.getRangeAt(0) : null;
  if (!range) return;

  // Get the current content
  const content = flag === "ENV" ? editingNoteValue.value : newNote.value;

  // Preserve text before and after the mention being typed
  const beforeMention = content.slice(0, mentionStart.value); // Text before "@"
  const afterMention = content.slice(mentionStart.value); // Text after "@"

  // Find the end of the mention (first space, punctuation, or end of string)
  const mentionEndMatch = afterMention.match(/(\s|<\/?[a-z][\s\S]*>|&nbsp;|$)/);
  const mentionEndIndex = mentionEndMatch ? mentionEndMatch.index : afterMention.length;

  // Extract remaining text after the mention
  const remainingText = afterMention.slice(mentionEndIndex);

  // Format mention
  const nameParts = user.text.split(" ");
  const formattedName = `${nameParts[0]} ${nameParts[nameParts.length - 1]}`.trim();
  const mentionTag = `<span class="tagged-user">@${formattedName}</span>&nbsp;`;

  // Insert mention at the correct position
  if (flag === "ENV") {
    editingNoteValue.value = beforeMention + mentionTag + remainingText;
    showSuggestionsInEdit.value = false;
  } else {
    newNote.value = beforeMention + mentionTag + remainingText;
    showSuggestions.value = false;
  }

  mentionStart.value = -1;

  // Restore Cursor Position after mention insertion
  setTimeout(() => {
    if (editor) {
      const mentionSpan = editor.querySelector(".tagged-user:last-child");
      if (mentionSpan && mentionSpan.nextSibling) {
        range.setStartAfter(mentionSpan.nextSibling);
        range.setEndAfter(mentionSpan.nextSibling);
      } else {
        range.setStartAfter(mentionSpan);
        range.setEndAfter(mentionSpan);
      }
      selection.removeAllRanges();
      selection.addRange(range);
    }
  }, 0);
};

const extractMentionedUsers = (text) => {
  const mentionedNames = [...text.matchAll(/@([\w\s]+)/g)].map(match => match[1].trim().toLowerCase());
  return projectEmployeeList.value.filter(emp => {
    const empFullName = emp.text.trim().toLowerCase();
    const empParts = empFullName.split(/\s+/);
    const empFirstName = empParts[0];
    const empLastName = empParts[empParts.length - 1];

    return mentionedNames.some(name => {
      const mention = name.toLowerCase();
      return (
        mention === empFullName || // full match
        mention === `${empFirstName} ${empLastName}` // first + last match
      );
    });
  }).map(emp => emp.value);
};

// --------------------------------------------------------------------------------------------------------------------------------------------------
// Advance Filter:- Dropdown Functions
// --------------------------------------------------------------------------------------------------------------------------------------------------

const projectEmployeeList = ref([]);

function getProjectEmployees (projectId) {
  projectService.getProjectEmployees(projectId).then((resp) => {
    const responseData = resp.map((item) => ({ text: item.text, value: item.value }));
    projectEmployeeList.value = responseData;
  });
}

// Saves the note being edited (note given) or the new note (no note). Resolves true when it was
// saved; false when there was nothing to save or the API refused it (the interceptor shows why).
const persistNote = async (note = null) => {
  const isEditing = !!note;
  const noteValue = (isEditing ? editingNoteValue.value : newNote.value) || "";
  if (isEditorEmpty(noteValue)) return false;

  // Extract mentioned users from the note
  const mentionedUsers = extractMentionedUsers(noteValue);
  const payload = {
    id: isEditing ? note.id : null,
    subModuleId: isEditing ? note.subModuleId : activeNoteContext.value.subModuleId,
    moduleId: isEditing ? note.moduleId : activeNoteContext.value.moduleId,
    note: noteValue,
    noteTypeId: isEditing ? note.noteTypeId : activeNoteContext.value.noteTypeId,
    type: isEditing ? note.type : activeNoteContext.value.type,
    module: isEditing ? note.module : activeNoteContext.value.module,
    sub_Module: isEditing ? note.sub_Module : activeNoteContext.value.sub_Module,
    taggedPersonId: mentionedUsers.join(",")
  };
  try {
    await commonService.saveNote(payload);
  } catch (error) {
    console.error("Error in submitting the note:", error);
    return false;
  }
  notifySuccess({ message: "Note is saved successfully." });
  getAllRequirementNoteByTypeAndRecord();
  if (isEditing) {
    editingNoteId.value = null;
    originalNoteValue.value = "";
  } else {
    newNote.value = ""; // clear input after add
  }
  return true;
};

// save note (Send / ✓ buttons)
const sendNote = async (note = null) => {
  // Prevent double submit
  if (processing.value || editNoteProcessing.value) return;
  const isEditing = !!note;
  const noteValue = (isEditing ? editingNoteValue.value : newNote.value) || "";
  if (isEditorEmpty(noteValue)) {
    if (isEditing) editingNoteId.value = null; // close edit mode
    return;
  }

  // Enable correct loader
  if (isEditing) {
    editNoteProcessing.value = true;
  } else {
    processing.value = true;
  }
  try {
    await persistNote(note);
  } finally {
    setTimeout(() => {
      processing.value = false;
      editNoteProcessing.value = false;
    }, 1500);
  }
};

// Saves what is unsaved: the open edit, and with scope "all" the new note too. Stops at the first failure.
const saveChanges = async (scope) => {
  if (editDirty.value) {
    const note = notes.value.find((n) => n.id === editingNoteId.value);
    if (!note) return false;
    if (isEditorEmpty(editingNoteValue.value)) {
      notifyWarning({ message: "The note cannot be empty. Add some text or discard the changes." });
      return false;
    }
    editNoteProcessing.value = true;
    try {
      if (!(await persistNote(note))) return false;
    } finally {
      editNoteProcessing.value = false;
    }
  }
  if (scope !== "edit" && draftDirty.value) {
    processing.value = true;
    try {
      if (!(await persistNote())) return false;
    } finally {
      processing.value = false;
    }
  }
  return true;
};

const discardChanges = (scope) => {
  if (editingNoteId.value) {
    cancelEditing(notes.value.find((n) => n.id === editingNoteId.value));
  }
  if (scope !== "edit") newNote.value = "";
};

// Before leaving the note being edited ("edit") or the whole tab ("all"): Save or Discard what is
// unsaved. Resolves true when it is fine to move on, false (stay) when the save failed.
const confirmLeave = async (scope = "all") => {
  if (!isDirtyIn(scope)) return true;
  const save = await confirm({
    title: "Unsaved changes",
    message: "You have unsaved changes in this note. Save them before continuing?",
    confirmLabel: "Save",
    cancelLabel: "Discard"
  });
  if (save) return saveChanges(scope);
  discardChanges(scope);
  return true;
};

defineExpose({ isDirty, confirmLeave });

// onDelete
const onDelete = (item) => {
  // activeRowId.value = item.id;
  zwConfirmDelete({ data: `${item.user.person.firstName + " " + item.user.person.lastName}` }, () => {
    commonService.deleteNote(item.id).then(resp => {
      notifySuccess({ message: "Note is deleted successfully." });
      getAllRequirementNoteByTypeAndRecord();
    });
  }, () => {
  });
};

// Watch requirement ID
watch(
  () => props.id,
  (newId) => {
    if (newId) {
      getAllRequirementNoteByTypeAndRecord();
    }
  },
  { immediate: true }
);

onMounted(async () => {
  getProjectEmployees(projectId);
});

</script>
<style scoped>
:deep(.q-timeline__content) {
  padding-bottom: 0 !important;
}
:deep(.q-timeline__subtitle) {
  color: #1b75ab !important;
}
.note-row {
  display: flex;
  align-items: center;
  gap: 6px;
}

.note-row .label {
  font-weight: bold;
  white-space: nowrap;
}
.note-input {
  flex: 1;
  min-width: 100px;
}
.note-text {
  display: inline-block; /* shrink-wraps to text width */
}
.note-row .q-btn {
  visibility: hidden;
}

.note-row:hover .q-btn {
  visibility: visible;
}
.tagged-user {
  color: var(--q-primary); /* Apply primary color */
  font-weight: bold;
  background-color: rgba(33, 150, 243, 0.1); /* Light blue background */
  padding: 2px 4px;
  border-radius: 4px;
  display: inline-block;
}
.mention-dropdown {
  width: 300px;
  max-width: 100%;
  max-height: 200px;
  overflow-y: auto;
}
:deep(.edit-note-editor) {
  max-height: 65vh;
  display: flex;
  flex-direction: column;
}
/* Keep the edit toolbar visible even when editor loses focus */
:deep(.edit-note-editor .q-editor__toolbar) {
  display: flex !important;
  visibility: visible !important;
  opacity: 1 !important;
  height: auto !important;
  pointer-events: auto !important;
  position: sticky;
  top: 0;
  z-index: 5;
  background: white;
}
/* Keep toolbar controls visible */
:deep(.edit-note-editor .q-editor__toolbar .q-btn) {
  display: inline-flex !important;
  visibility: visible !important;
  opacity: 1 !important;
}
:deep(.edit-note-editor .q-editor__content) {
  min-height: 120px;
  max-height: 50vh;
  overflow-y: auto;
}
/* Show hand cursor when hovering over links */
:deep(.edit-note-editor .q-editor__content a) {
  cursor: pointer !important;
  text-decoration: underline;
}

:deep(.note-text a) {
  cursor: pointer !important;
  text-decoration: underline;
}
</style>
