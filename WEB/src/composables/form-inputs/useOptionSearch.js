import { reactive } from "vue";

// Type-to-search for the standard dropdowns (_multiSelectDropdown, _singleSelectDropdown) when their options
// are a list the page already holds and shares with other parts of the screen. The dropdown hands what is
// typed to a `filter` function and expects its options to narrow; useDropdown's own filter narrows the
// shared list itself, which would also narrow everything else drawn from it (chips, tiles, row badges).
// Here the typed text is kept per dropdown and the narrowed copy is made on the way in:
//
//   const { filterFor, narrow } = useOptionSearch();
//   <multiSelectDropdown :options="narrow('owner', employees)" :filter="filterFor('owner')" />
//
// Options are { text, value }.
export function useOptionSearch () {
  const needles = reactive({});
  const filterFns = {};

  // One function per dropdown, made once, so the dropdown is not re-wired on every render.
  function filterFor (key) {
    if (!filterFns[key]) {
      filterFns[key] = (text, update) => update(() => { needles[key] = String(text || "").trim().toLowerCase(); });
    }
    return filterFns[key];
  }

  function narrow (key, options) {
    const list = options || [];
    const needle = needles[key] || "";
    return needle ? list.filter((o) => String(o.text ?? "").toLowerCase().includes(needle)) : list;
  }

  return { filterFor, narrow };
}
