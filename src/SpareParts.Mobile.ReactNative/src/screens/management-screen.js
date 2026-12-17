const React = require("react");
const { Alert, Pressable, ScrollView, Text, View } = require("react-native");
const { managementSections } = require("../core/app-config");
const { crudConfigs } = require("../admin/crud-config");
const { emptyForm, formFromRow, matchesRow, rowId } = require("../admin/resource-utils");
const { CrudResourceService, ResourceService } = require("../services/resource-service");
const {
  ResourceEditorPanel,
  ResourceListPanel,
  WorkspaceLauncher
} = require("../components/admin/crud-workspace");
const { ScreenHeader, ScreenScroll, StatusText } = require("../components/ui");
const { findParts, partsById } = require("../components/parts/part-lookup");
const { usePartSearch } = require("../components/parts/use-part-search");
const { useTheme } = require("../theme/theme-context");
const { rowTitle } = require("../core/formatters");

const { useCallback, useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const partsPerPage = 100;

function ManagementScreen({ api, onNavigate, adminScreens, activeScreenKey }) {
  const { styles, t } = useTheme();
  const [managementTab, setManagementTab] = useState("workspaces");
  const [sectionKey, setSectionKey] = useState(managementSections[0].key);
  const [rows, setRows] = useState([]);
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState({});
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  const section = managementSections.find((item) => item.key === sectionKey) || managementSections[0];
  const sectionLabel = t(`management.sections.${section.key}`, section.label);
  const crudConfig = crudConfigs[section.key];
  const service = useMemo(
    () => crudConfig ? new CrudResourceService(api, crudConfig) : new ResourceService(api),
    [api, crudConfig]
  );
  // Parts are too many to load: the server searches them, and the part being edited is kept apart from the list.
  const isParts = section.key === "parts";
  const partFilters = useMemo(() => ({ q: search.trim().slice(0, 100), wide: true }), [search]);
  const { result: partResult, isSearching, error: partError, showMore, refresh: refreshParts } = usePartSearch(api, partFilters, {
    pageSize: partsPerPage,
    enabled: isParts && managementTab === "records"
  });
  const [selectedPart, setSelectedPart] = useState(null);
  const selectedPartId = useRef(null);
  const choosePart = useCallback((part) => {
    selectedPartId.current = part ? part.id : null;
    setSelectedPart(part || null);
  }, []);

  const selectedListRow = useMemo(
    () => crudConfig ? rows.find((row) => String(rowId(row, crudConfig)) === String(selectedId)) || null : null,
    [crudConfig, rows, selectedId]
  );
  const selectedRow = isParts ? selectedPart : selectedListRow;
  const visibleRows = useMemo(
    () => isParts ? partResult.items : rows.filter((row) => matchesRow(row, search)),
    [isParts, partResult.items, rows, search]
  );

  const load = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("management.loading", `Loading ${sectionLabel.toLowerCase()}...`, { label: sectionLabel.toLowerCase() }));

    try {
      if (isParts) {
        const [current] = await partsById(api, [selectedPartId.current]);
        choosePart(current || (await findParts(api, {}, 1)).items[0]);
        setRows([]);
        setStatus(t("management.loaded", `${sectionLabel} loaded.`, { label: sectionLabel }));
        return;
      }

      const nextRows = await service.list(section.endpoint);
      setRows(nextRows);

      if (crudConfig) {
        setSelectedId((current) => {
          if (current && nextRows.some((row) => String(rowId(row, crudConfig)) === String(current))) return current;
          return String(rowId(nextRows[0], crudConfig) || "");
        });
      }

      setStatus(t("management.loaded", `${sectionLabel} loaded.`, { label: sectionLabel }));
    } catch (error) {
      setRows([]);
      setStatus(error.message || t("management.loadError", `Could not load ${sectionLabel.toLowerCase()}.`, { label: sectionLabel.toLowerCase() }));
    } finally {
      setIsLoading(false);
    }
  }, [api, choosePart, crudConfig, isParts, section, sectionLabel, service, t]);

  const reload = useCallback(
    () => Promise.all([load(), isParts ? refreshParts() : null]),
    [isParts, load, refreshParts]
  );

  useEffect(() => {
    if (managementTab === "records") load();
  }, [load, managementTab]);

  useEffect(() => {
    setSearch("");
    setSelectedId("");
    choosePart(null);
    setForm(crudConfig ? emptyForm(crudConfig) : {});
  }, [choosePart, crudConfig, section.key]);

  useEffect(() => {
    if (crudConfig) setForm(formFromRow(selectedRow, crudConfig));
  }, [crudConfig, selectedRow]);

  const startNew = useCallback(() => {
    if (!crudConfig) return;
    setSelectedId("");
    choosePart(null);
    setForm(emptyForm(crudConfig));
    setStatus(t("management.newReady", `New ${sectionLabel.toLowerCase()} form ready.`, { label: sectionLabel.toLowerCase() }));
  }, [choosePart, crudConfig, sectionLabel, t]);

  const setFormValue = useCallback((key, value) => {
    setForm((current) => ({ ...current, [key]: value }));
  }, []);

  const save = useCallback(async () => {
    if (!crudConfig) return;

    setIsSaving(true);
    try {
      await service.save(selectedRow, form);
      setStatus(selectedRow
        ? t("management.updated", `${sectionLabel} updated.`, { label: sectionLabel })
        : t("management.created", `${sectionLabel} created.`, { label: sectionLabel }));
      await reload();
    } catch (error) {
      setStatus(error.message || t("management.saveError", `Could not save ${sectionLabel.toLowerCase()}.`, { label: sectionLabel.toLowerCase() }));
    } finally {
      setIsSaving(false);
    }
  }, [crudConfig, form, reload, sectionLabel, selectedRow, service, t]);

  const remove = useCallback(async () => {
    if (!crudConfig || !selectedRow) return;

    setIsSaving(true);
    try {
      await service.remove(selectedRow);
      setStatus(t("management.deleted", `${sectionLabel} deleted.`, { label: sectionLabel }));
      setSelectedId("");
      choosePart(null);
      await reload();
    } catch (error) {
      setStatus(error.message || t("management.deleteError", `Could not delete ${sectionLabel.toLowerCase()}.`, { label: sectionLabel.toLowerCase() }));
    } finally {
      setIsSaving(false);
    }
  }, [choosePart, crudConfig, reload, sectionLabel, selectedRow, service, t]);

  const confirmRemove = useCallback(() => {
    if (!selectedRow) {
      setStatus(t("management.selectFirst", `Select a ${sectionLabel.toLowerCase()} row first.`, { label: sectionLabel.toLowerCase() }));
      return;
    }

    Alert.alert(
      t("management.deleteQuestion", `Delete ${sectionLabel}?`, { label: sectionLabel }),
      t("management.deleteMessage", `Delete ${rowTitle(selectedRow)}?`, { name: rowTitle(selectedRow) }),
      [
        { text: t("common.cancel", "Cancel"), style: "cancel" },
        { text: t("common.delete", "Delete"), style: "destructive", onPress: () => { remove(); } }
      ]
    );
  }, [remove, sectionLabel, selectedRow, t]);

  return el(ScreenScroll, null,
    el(ScreenHeader, {
      title: t("management.title", "Management"),
      actionTitle: managementTab === "records" ? t("common.refresh", "Refresh") : null,
      onAction: reload,
      loading: isLoading
    }),
    el(ScrollView, {
      horizontal: true,
      showsHorizontalScrollIndicator: false,
      contentContainerStyle: styles.segmentRail
    },
      [
        { key: "workspaces", label: t("management.workspaces", "Workspaces") },
        { key: "records", label: t("management.records", "Records") }
      ].map((item) =>
        el(Pressable, {
          key: item.key,
          style: [styles.segmentButton, item.key === managementTab && styles.segmentButtonActive],
          onPress: () => setManagementTab(item.key)
        }, el(Text, { style: [styles.segmentText, item.key === managementTab && styles.segmentTextActive] }, item.label))
      )
    ),
    managementTab === "workspaces" && el(WorkspaceLauncher, {
      activeScreenKey,
      adminScreens,
      onNavigate
    }),
    managementTab === "records" && el(React.Fragment, null,
      el(ScrollView, {
        horizontal: true,
        showsHorizontalScrollIndicator: false,
        contentContainerStyle: styles.segmentRail
      },
      managementSections.map((item) =>
        el(Pressable, {
          key: item.key,
          style: [styles.segmentButton, item.key === section.key && styles.segmentButtonActive],
          onPress: () => setSectionKey(item.key)
        }, el(Text, { style: [styles.segmentText, item.key === section.key && styles.segmentTextActive] }, t(`management.sections.${item.key}`, item.label)))
      )
      ),
      el(StatusText, { value: (isParts && partError) || status }),
      el(View, { style: styles.managementWorkspaceGrid },
        el(ResourceListPanel, {
        section,
        sectionLabel,
        crudConfig,
          rows: visibleRows,
          totalCount: isParts ? partResult.totalCount : visibleRows.length,
          isSearching: isParts && isSearching,
          search,
          selectedId: isParts ? selectedPart?.id : selectedId,
          onSearch: setSearch,
          onSelect: isParts
            ? (id) => choosePart(partResult.items.find((part) => String(part.id) === id))
            : setSelectedId,
          onMore: showMore
        }),
        el(ResourceEditorPanel, {
        section,
        sectionLabel,
        crudConfig,
          selectedRow,
          form,
          isSaving,
          onDelete: confirmRemove,
          onFieldChange: setFormValue,
          onNew: startNew,
          onSave: save
        })
      )
    )
  );
}

module.exports = { ManagementScreen };
