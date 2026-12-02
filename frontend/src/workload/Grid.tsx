import { useEffect, useMemo, useRef, useState } from "react";
import {
  Search,
  SlidersHorizontal,
  Columns3,
  Maximize2,
  Minimize2,
  Plus,
  Pencil,
  Trash2,
  MoreHorizontal,
  ListFilter,
  GripVertical,
  Rows3,
  Link2,
  ChevronLeft,
  ChevronRight,
} from "lucide-react";
import { Dialog } from "./Dialog";
import {
  blank,
  fmt,
  group2,
  group6,
  labels2,
  labels6,
  num,
  total,
  type Row,
} from "./model";

type Props = {
  rows: Row[];
  six?: boolean;
  readOnly?: boolean;
  change?: (rows: Row[]) => void;
  baseline?: Row[];
  languageOf?: (id: string) => string;
  extra?: React.ReactNode;
};
export function Grid({
  rows,
  six = false,
  readOnly = false,
  change,
  baseline = [],
  languageOf,
  extra,
}: Props) {
  const labels = six ? labels6 : labels2,
    group = six ? group6 : group2;
  const [search, setSearch] = useState(""),
    [filters, setFilters] = useState(false),
    [language, setLanguage] = useState(""),
    [subject, setSubject] = useState(""),
    [groupName, setGroupName] = useState("");
  const [hidden, setHidden] = useState<number[]>([]),
    [columns, setColumns] = useState(false),
    [full, setFull] = useState(false),
    [comfortable, setComfortable] = useState(false);
  const [selected, select] = useState<string[]>([]),
    [edit, setEdit] = useState<{ row: Row; isNew: boolean } | null>(null),
    [remove, setRemove] = useState(false);
  const [page, setPage] = useState(0),
    [sort, setSort] = useState<{ col: number; dir: number } | null>(null),
    [widths, setWidths] = useState<Record<number, number>>({});
  const [cell, setCell] = useState<{ id: string; col: number } | null>(null),
    [collapsed, setCollapsed] = useState<string[]>([]),
    [grouped, setGrouped] = useState(false);
  const [inline, setInline] = useState(false);
  const table = useRef<HTMLTableElement>(null);
  const subjectCol = six ? 1 : 3,
    groupCol = six ? 2 : 0;
  const ordered = [
    groupCol,
    subjectCol,
    ...labels
      .map((_, i) => i)
      .filter((i) => i !== groupCol && i !== subjectCol),
  ].filter((i) => !hidden.includes(i));
  const width = (i: number) =>
    widths[i] ?? (i === subjectCol ? 215 : i === groupCol ? 96 : 115);
  const locked = (i: number) =>
    readOnly || !change || (six && (i < 6 || [8, 11, 24, 30].includes(i)));
  const old = useMemo(
    () => new Map(baseline.map((r) => [r.id, r])),
    [baseline],
  );
  const lang = (r: Row) => (six ? (languageOf?.(r.id) ?? "") : r.cells[1]);
  const filtered = useMemo(() => {
    const lower = (s: string) => s.toLocaleLowerCase("az");
    const result = rows.filter(
      (r) =>
        (!search || lower(r.cells.join(" ")).includes(lower(search))) &&
        (!language || lang(r) === language) &&
        (!groupName || lower(r.cells[groupCol]).includes(lower(groupName))) &&
        (!subject || lower(r.cells[subjectCol]).includes(lower(subject))),
    );
    if (sort)
      result.sort(
        (a, b) =>
          a.cells[sort.col].localeCompare(b.cells[sort.col], "az", {
            numeric: true,
          }) * sort.dir,
      );
    if (grouped)
      result.sort((a, b) =>
        a.cells[subjectCol].localeCompare(b.cells[subjectCol], "az"),
      );
    return result;
  }, [rows, search, language, groupName, subject, sort, grouped, languageOf]);
  const maxPage = Math.max(0, Math.ceil(filtered.length / 40) - 1),
    current = Math.min(page, maxPage),
    visible = filtered.slice(current * 40, current * 40 + 40);
  const checked = rows.filter((r) => selected.includes(r.id));
  const bands: { name: string; count: number }[] = [];
  ordered.forEach((i) => {
    const name = group(i);
    if (bands.at(-1)?.name === name) bands[bands.length - 1].count++;
    else bands.push({ name, count: 1 });
  });
  const update = (row: Row) =>
    change?.(rows.map((r) => (r.id === row.id ? row : r)));
  const setValue = (r: Row, col: number, value: string) => {
    const cells = r.cells.slice();
    cells[col] = value;
    if (six) {
      cells[8] = cells[6];
      cells[11] = cells[9];
      cells[30] = String(
        [5, 8, 11, ...Array.from({ length: 18 }, (_, j) => j + 12)].reduce(
          (n, j) => n + num(cells[j]),
          0,
        ),
      );
    }
    return { ...r, cells };
  };
  useEffect(() => {
    setPage(0);
  }, [search, language, subject, groupName]);
  useEffect(() => {
    if (!full) return;
    const esc = (e: KeyboardEvent) => {
      if (e.key === "Escape" && !document.querySelector("dialog[open]"))
        setFull(false);
    };
    window.addEventListener("keydown", esc);
    return () => window.removeEventListener("keydown", esc);
  }, [full]);
  const sticky = (col: number) =>
    col === groupCol
      ? { left: 38 }
      : col === subjectCol
        ? { left: 38 + width(groupCol) }
        : {};
  function move(e: React.KeyboardEvent, id: string, col: number) {
    if ((e.target as HTMLElement).tagName === "INPUT") return;
    if (e.key === "Enter" && !locked(col)) {
      e.preventDefault();
      setCell({ id, col });
      setInline(true);
      return;
    }
    const dirs: Record<string, [number, number]> = {
      ArrowDown: [1, 0],
      ArrowUp: [-1, 0],
      ArrowLeft: [0, -1],
      ArrowRight: [0, 1],
    };
    if (!dirs[e.key]) return;
    const [dy, dx] = dirs[e.key],
      valid = visible.filter(
        (r) => !grouped || !collapsed.includes(r.cells[subjectCol]),
      );
    const next = valid[valid.findIndex((r) => r.id === id) + dy],
      column = ordered[ordered.indexOf(col) + dx];
    if (next && column !== undefined) {
      e.preventDefault();
      table.current
        ?.querySelector<HTMLElement>(
          '[data-row="' + next.id + '"][data-col="' + column + '"]',
        )
        ?.focus();
    }
  }
  const toggle = (id: string) =>
    select((list) =>
      list.includes(id) ? list.filter((v) => v !== id) : [...list, id],
    );
  const rendered: React.ReactNode[] = [];
  visible.forEach((r, idx) => {
    const name = r.cells[subjectCol];
    if (grouped && (idx === 0 || visible[idx - 1].cells[subjectCol] !== name))
      rendered.push(
        <tr key={"subject" + r.id} className="wl-band">
          <td colSpan={ordered.length + 2}>
            <button
              onClick={() =>
                setCollapsed((a) =>
                  a.includes(name) ? a.filter((v) => v !== name) : [...a, name],
                )
              }
            >
              {collapsed.includes(name) ? "▸" : "▾"} {name}
            </button>
          </td>
        </tr>,
      );
    if (grouped && collapsed.includes(name)) return;
    rendered.push(
      <tr key={r.id} data-selected={selected.includes(r.id)}>
        <td className="wl-pin wl-check">
          <input
            type="checkbox"
            aria-label={r.cells[groupCol] + " sətrini seç"}
            checked={selected.includes(r.id)}
            onChange={() => toggle(r.id)}
          />
        </td>
        {ordered.map((i) => {
          const active = cell?.id === r.id && cell.col === i;
          return (
            <td
              key={i}
              data-row={r.id}
              data-col={i}
              tabIndex={0}
              className={
                (i === groupCol || i === subjectCol ? "wl-pin " : "") +
                (active ? "wl-cell-on " : "") +
                (old.get(r.id) && old.get(r.id)!.cells[i] !== r.cells[i]
                  ? "wl-changed"
                  : "")
              }
              style={sticky(i)}
              onFocus={() => {
                if (!active) {
                  setInline(false);
                  setCell({ id: r.id, col: i });
                }
              }}
              onDoubleClick={() => {
                if (!locked(i)) {
                  setCell({ id: r.id, col: i });
                  setInline(true);
                }
              }}
              onKeyDown={(e) => move(e, r.id, i)}
              title={
                six && i === 24
                  ? "İmtahan nəzərdə tutulduqda tələbələrin sayı üçə bölünür"
                  : six && i === 30
                    ? "Mühazirə, məşğələ və laboratoriya cəmləri ilə digər yük saatlarının cəmi"
                    : r.source
              }
            >
              {active && inline && !locked(i) ? (
                <input
                  autoFocus
                  aria-label={labels[i]}
                  defaultValue={r.cells[i]}
                  onBlur={(e) => {
                    if (e.target.value !== r.cells[i])
                      update(setValue(r, i, e.target.value));
                    setInline(false);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "Enter") e.currentTarget.blur();
                    if (e.key === "Escape") {
                      e.currentTarget.value = r.cells[i];
                      e.currentTarget.blur();
                    }
                  }}
                />
              ) : (
                <>
                  {i === 5 && r.lecture && (
                    <Link2 size={12} aria-label={"Patok " + r.lecture} />
                  )}{" "}
                  {six &&
                  i >= 5 &&
                  r.cells[i] &&
                  Number.isFinite(Number(r.cells[i]))
                    ? fmt(Number(r.cells[i]))
                    : r.cells[i] || "—"}
                </>
              )}
            </td>
          );
        })}
        <td>
          <button
            className="wl-icon"
            aria-label={r.cells[groupCol] + " · sətir detalları"}
            onClick={() =>
              setEdit({ row: { ...r, cells: [...r.cells] }, isNew: false })
            }
          >
            <MoreHorizontal size={15} />
          </button>
        </td>
      </tr>,
    );
  });
  return (
    <section
      className={"wl-grid" + (full ? " wl-full" : "")}
      aria-label={six ? "Forma 6 cədvəli" : "Forma 2 cədvəli"}
    >
      <div className="wl-toolbar">
        <label className="wl-search">
          <Search />
          <input
            aria-label="Cədvəldə axtar"
            placeholder="Cədvəldə axtar"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </label>
        <button aria-expanded={filters} onClick={() => setFilters(!filters)}>
          <SlidersHorizontal />
          Filtrlər
        </button>
        <button onClick={() => setColumns(true)}>
          <Columns3 />
          Sütunlar
        </button>
        {!readOnly && !six && (
          <button onClick={() => setEdit({ row: blank(), isNew: true })}>
            <Plus />
            Yeni sətir
          </button>
        )}
        {!readOnly && (
          <button
            disabled={checked.length !== 1}
            onClick={() =>
              setEdit({
                row: { ...checked[0], cells: [...checked[0].cells] },
                isNew: false,
              })
            }
          >
            <Pencil />
            Redaktə et
          </button>
        )}
        {!readOnly && !six && (
          <button disabled={!checked.length} onClick={() => setRemove(true)}>
            <Trash2 />
            Sil
          </button>
        )}
        {six && (
          <button aria-pressed={grouped} onClick={() => setGrouped(!grouped)}>
            <ListFilter />
            Fənn üzrə qrupla
          </button>
        )}
        {extra}
        <button
          className="wl-icon"
          aria-label="Sətir sıxlığını dəyiş"
          title="Sətir sıxlığı"
          aria-pressed={comfortable}
          onClick={() => setComfortable(!comfortable)}
        >
          <Rows3 />
        </button>
        <button
          className="wl-icon"
          aria-label={full ? "Tam ekrandan çıx" : "Tam ekran"}
          title="Tam ekran"
          onClick={() => setFull(!full)}
        >
          {full ? <Minimize2 /> : <Maximize2 />}
        </button>
      </div>
      {filters && (
        <div className="wl-filters">
          <label>
            Tədris dili
            <select
              value={language}
              onChange={(e) => setLanguage(e.target.value)}
            >
              <option value="">Hamısı</option>
              {[...new Set(rows.map(lang))].filter(Boolean).map((v) => (
                <option key={v}>{v}</option>
              ))}
            </select>
          </label>
          <label>
            Qrup
            <input
              value={groupName}
              onChange={(e) => setGroupName(e.target.value)}
            />
          </label>
          <label>
            Fənn
            <input
              value={subject}
              onChange={(e) => setSubject(e.target.value)}
            />
          </label>
          <button
            onClick={() => {
              setLanguage("");
              setGroupName("");
              setSubject("");
              setSearch("");
            }}
          >
            Təmizlə
          </button>
        </div>
      )}
      <div className="wl-scroll">
        <table
          ref={table}
          className={"wl-data" + (comfortable ? " relaxed" : "")}
          style={{ width: ordered.reduce((n, i) => n + width(i), 88) }}
        >
          <colgroup>
            <col style={{ width: 38 }} />
            {ordered.map((i) => (
              <col key={i} style={{ width: width(i) }} />
            ))}
            <col style={{ width: 50 }} />
          </colgroup>
          <thead>
            <tr>
              <th></th>
              {bands.map((b, k) => (
                <th key={k} colSpan={b.count}>
                  {b.name}
                </th>
              ))}
              <th></th>
            </tr>
            <tr>
              <th className="wl-pin wl-check">
                <input
                  type="checkbox"
                  aria-label="Səhifədəki sətirləri seç"
                  checked={
                    !!visible.length &&
                    visible.every((r) => selected.includes(r.id))
                  }
                  onChange={(e) =>
                    select(
                      e.target.checked
                        ? [
                            ...new Set([
                              ...selected,
                              ...visible.map((r) => r.id),
                            ]),
                          ]
                        : selected.filter(
                            (id) => !visible.some((r) => r.id === id),
                          ),
                    )
                  }
                />
              </th>
              {ordered.map((i) => (
                <th
                  key={i}
                  style={sticky(i)}
                  className={i === groupCol || i === subjectCol ? "wl-pin" : ""}
                  aria-sort={
                    sort?.col === i
                      ? sort.dir === 1
                        ? "ascending"
                        : "descending"
                      : "none"
                  }
                >
                  <button
                    onClick={() =>
                      setSort({ col: i, dir: sort?.col === i ? -sort.dir : 1 })
                    }
                  >
                    {labels[i]}{" "}
                    {sort?.col === i ? (sort.dir === 1 ? "↑" : "↓") : ""}
                  </button>
                  <span
                    className="wl-resize"
                    title="Sütun enini dəyiş"
                    onPointerDown={(e) => {
                      e.currentTarget.setPointerCapture(e.pointerId);
                      const start = e.clientX,
                        initial = width(i),
                        el = e.currentTarget;
                      el.onpointermove = (ev) =>
                        setWidths((prev) => ({
                          ...prev,
                          [i]: Math.min(
                            520,
                            Math.max(78, initial + ev.clientX - start),
                          ),
                        }));
                      el.onlostpointercapture = () => {
                        el.onpointermove = null;
                      };
                    }}
                  >
                    <GripVertical size={10} />
                  </span>
                </th>
              ))}
              <th>Seçim</th>
            </tr>
          </thead>
          <tbody>{rendered}</tbody>
          {six && rows.length > 0 && (
            <tfoot>
              <tr>
                <td colSpan={ordered.length + 2}>
                  Göstərilən yük <b>{fmt(total(filtered))} saat</b>
                </td>
              </tr>
            </tfoot>
          )}
        </table>
      </div>
      {!filtered.length && (
        <div className="wl-empty">
          {rows.length
            ? "Axtarışa uyğun sətir yoxdur."
            : "Cədvəldə sətir yoxdur."}
        </div>
      )}
      <footer className="wl-pagination">
        <span>
          {filtered.length} sətir
          {checked.length > 0 ? " · " + checked.length + " seçilib" : ""}
        </span>
        <button
          disabled={!current}
          aria-label="Əvvəlki səhifə"
          onClick={() => setPage(current - 1)}
        >
          <ChevronLeft />
        </button>
        <span>
          {current + 1} / {maxPage + 1}
        </span>
        <button
          disabled={current === maxPage}
          aria-label="Növbəti səhifə"
          onClick={() => setPage(current + 1)}
        >
          <ChevronRight />
        </button>
      </footer>
      {columns && (
        <Dialog title="Görünən sütunlar" close={() => setColumns(false)}>
          <div className="wl-options">
            {labels.map((v, i) => (
              <label key={i}>
                <input
                  type="checkbox"
                  disabled={i === subjectCol || i === groupCol}
                  checked={!hidden.includes(i)}
                  onChange={() =>
                    setHidden((a) =>
                      a.includes(i) ? a.filter((v) => v !== i) : [...a, i],
                    )
                  }
                />
                {group(i)} · {v}
              </label>
            ))}
          </div>
        </Dialog>
      )}
      {edit && (
        <Dialog
          drawer
          title={
            edit.isNew
              ? "Yeni sətir"
              : edit.row.cells[subjectCol] || "Sətir detalları"
          }
          close={() => setEdit(null)}
        >
          <p>
            {edit.row.source}
            {edit.row.lecture ? " · Patok " + edit.row.lecture : ""}
          </p>
          <div className="wl-fields">
            {labels.map((v, i) => (
              <label key={i}>
                {v}
                <input
                  value={edit.row.cells[i]}
                  readOnly={locked(i)}
                  onChange={(e) =>
                    setEdit({
                      ...edit,
                      row: setValue(edit.row, i, e.target.value),
                    })
                  }
                />
              </label>
            ))}
            {!six && (
              <label>
                Birgə mühazirə işarəsi
                <input
                  readOnly={readOnly}
                  value={edit.row.lecture ?? ""}
                  onChange={(e) =>
                    setEdit({
                      ...edit,
                      row: { ...edit.row, lecture: e.target.value || null },
                    })
                  }
                />
              </label>
            )}
          </div>
          {!readOnly && (
            <footer>
              <button
                className="wl-primary"
                onClick={() => {
                  if (edit.isNew) change?.([...rows, edit.row]);
                  else update(edit.row);
                  setEdit(null);
                }}
              >
                Tətbiq et
              </button>
            </footer>
          )}
        </Dialog>
      )}
      {remove && (
        <Dialog
          title="Seçilmiş sətirlər silinsin?"
          close={() => setRemove(false)}
        >
          <p>{checked.length} sətir cari qaralamadan çıxarılacaq.</p>
          <footer>
            <button onClick={() => setRemove(false)}>Ləğv et</button>
            <button
              className="wl-danger"
              onClick={() => {
                change?.(rows.filter((r) => !selected.includes(r.id)));
                select([]);
                setRemove(false);
              }}
            >
              Sətirləri sil
            </button>
          </footer>
        </Dialog>
      )}
    </section>
  );
}
