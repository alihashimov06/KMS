import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Check,
  Download,
  GripVertical,
  LockKeyhole,
  Search,
  Undo2,
  UsersRound,
} from "lucide-react";
import { api } from "../session";
import { loadPages } from "../loadPages";
import { Failure, Loading } from "../common";
import { Dialog } from "./Dialog";
import {
  fmt,
  distributableColumns,
  total as overallHours,
  kind,
  missing3,
  num,
  type Assignment,
  type State,
  type Teacher,
  type Commit,
} from "./model";

type Item = {
  rowId: string;
  column: number;
  hours: number;
  subject: string;
  group: string;
  language: string;
};
const key = (a: { rowId: string; column: number }) => a.rowId + "/" + a.column;
export function AllocationPage({
  state,
  path,
  commit,
  exportFile,
  readonly,
  busy,
  guard,
}: {
  state: State;
  path: string;
  commit: Commit;
  exportFile: () => void;
  readonly: boolean;
  busy: boolean;
  guard: (v: boolean) => void;
}) {
  const teachers = useQuery({
    queryKey: ["workload-teachers"],
    queryFn: () =>
      loadPages<Teacher>("teachers", { employmentStatus: "Active" }),
  });
  const rules = useQuery({
    queryKey: [path, "rules"],
    queryFn: () =>
      api<{
        partialColumns: number[];
        targets: Record<string, number>;
        warningHours: Record<string, number>;
      }>(path + "/rules"),
  });
  const [hours, setHours] = useState("");
  const [assign, setAssign] = useState(state.assignments),
    [undo, setUndo] = useState<Assignment[] | null>(null);
  const [view, setView] = useState(false),
    [query, setQuery] = useState(""),
    [group, setGroup] = useState(""),
    [lang, setLang] = useState(""),
    [type, setType] = useState(""),
    [status, setStatus] = useState(""),
    [person, setPerson] = useState(""),
    [selected, setSelected] = useState(""),
    [target, setTarget] = useState<Teacher | null>(null),
    [details, setDetails] = useState<Teacher | null>(null),
    [over, setOver] = useState(""),
    [report, setReport] = useState(false);
  const dirty = JSON.stringify(assign) !== JSON.stringify(state.assignments);
  function replace(next: Assignment[]) {
    setUndo(assign);
    setAssign(next);
    guard(JSON.stringify(next) !== JSON.stringify(state.assignments));
  }
  const plans = new Map(state.rows.map((r) => [r.id, r]));
  const items: Item[] = state.six.flatMap((r) =>
    distributableColumns
      .filter((c) => num(r.cells[c]) > 0)
      .map((c) => ({
        rowId: r.id,
        column: c,
        hours: num(r.cells[c]),
        subject: r.cells[1],
        group:
          c === 5 && r.lecture
            ? state.rows
                .filter((p) => p.lecture === r.lecture)
                .map((p) => p.cells[0])
                .join(" + ")
            : r.cells[2],
        language: plans.get(r.id)?.cells[1] ?? "",
      })),
  );
  const chosen = items.find((i) => key(i) === selected),
    owners = new Map(assign.map((a) => [key(a), a.teacherId]));
  const total = items.reduce((s, i) => s + i.hours, 0),
    used = assign.reduce((s, i) => s + i.hours, 0);
  const teacherLoad = (id: string) =>
    assign.filter((a) => a.teacherId === id).reduce((s, a) => s + a.hours, 0);
  const allocated = new Map<string, number>();
  for (const a of assign)
    allocated.set(key(a), (allocated.get(key(a)) ?? 0) + a.hours);
  function itemStatus(i: Item) {
    const hours = allocated.get(key(i)) ?? 0;
    return hours === 0 ? "free" : hours < i.hours ? "partial" : "assigned";
  }
  const visible = items.filter(
    (i) =>
      i.subject
        .toLocaleLowerCase("az")
        .includes(query.toLocaleLowerCase("az")) &&
      i.group.includes(group) &&
      (!lang || lang === i.language) &&
      (!type || type === kind(i.column)) &&
      (!status || status === itemStatus(i)),
  );
  const people = teachers.data ?? [],
    list = people.filter((t) =>
      (t.firstName + " " + t.lastName)
        .toLocaleLowerCase("az")
        .includes(person.toLocaleLowerCase("az")),
    );
  const open =
    !!rules.data && state.sixChecked && !state.review && !readonly && !busy;
  const partial =
    !!chosen && !!rules.data?.partialColumns.includes(chosen.column);
  const otherHours = assign
    .filter((a) => key(a) === selected && a.teacherId !== target?.id)
    .reduce((n, a) => n + a.hours, 0);
  const ownHours =
    assign.find((a) => key(a) === selected && a.teacherId === target?.id)
      ?.hours ?? 0;
  const amount = chosen ? (partial ? Number(hours) : chosen.hours) : 0;
  const valid =
    chosen &&
    Number.isFinite(amount) &&
    amount > 0 &&
    amount <= (partial ? chosen.hours - otherHours : chosen.hours);
  const projected = target ? teacherLoad(target.id) - ownHours + amount : 0;
  const capacity = (t: Teacher, used: number) => {
    const limit = rules.data?.targets[t.id];
    if (!limit) return <small>{fmt(used)} saat · Norma təyin edilməyib</small>;
    const warning = rules.data?.warningHours[t.id];
    const tone =
      used > limit
        ? "over"
        : used === limit
          ? "reached"
          : warning != null && used >= warning
            ? "warn"
            : "part";
    return (
      <div className={"wl-capacity " + tone}>
        <small>
          {fmt(used)} / {fmt(limit)} saat ·{" "}
          {used > limit
            ? "Norma aşılıb"
            : "Qalıq " + fmt(limit - used) + " saat"}
        </small>
        <progress
          value={Math.min(limit, used)}
          max={limit}
          aria-label="Müəllimin iş yükü"
        />
      </div>
    );
  };
  function propose(t: Teacher, item: Item) {
    const rest = assign
      .filter((a) => key(a) === key(item) && a.teacherId !== t.id)
      .reduce((n, a) => n + a.hours, 0);
    setSelected(key(item));
    setHours(String(Math.max(0, item.hours - rest)));
    setTarget(t);
  }

  return (
    <>
      <div className="wl-note">
        <LockKeyhole />
        {missing3} Bu bölmədə yoxlanmış Forma 6 ilə sınaq bölgüsü aparmaq olar.
      </div>
      <div className="wl-stats">
        {[
          ["Ümumi iş yükü", fmt(overallHours(state.six))],
          ["Bölüşdürülmüş yük", fmt(used)],
          ["Bölüşdürülməmiş yük", fmt(total - used)],
          ["Müəllimlərin sayı", people.length],
        ].map(([n, v]) => (
          <div key={n}>
            <small>{n}</small>
            <strong>{v}</strong>
          </div>
        ))}
      </div>
      <progress
        aria-label="Bölgünün tamamlanması"
        value={used}
        max={total || 1}
      />
      <div className="wl-toolbar">
        <button aria-pressed={!view} onClick={() => setView(false)}>
          Fənlər üzrə
        </button>
        <button aria-pressed={view} onClick={() => setView(true)}>
          Müəllimlər üzrə
        </button>
        <button
          disabled={!undo || !open}
          onClick={() => {
            if (undo) {
              setAssign(undo);
              guard(JSON.stringify(undo) !== JSON.stringify(state.assignments));
              setUndo(null);
            }
          }}
        >
          <Undo2 />
          Geri al
        </button>
      </div>
      {rules.isError && <Failure error={rules.error} retry={rules.refetch} />}
      {teachers.isError ? (
        <Failure error={teachers.error} retry={teachers.refetch} />
      ) : !teachers.data ? (
        <Loading />
      ) : (
        <div className={"wl-allocation" + (view ? " wl-teachers-first" : "")}>
          <section className="wl-pane">
            <h3>Fənlər və dərs növləri</h3>
            <label className="wl-search">
              <Search />
              <input
                placeholder="Fənn axtar"
                aria-label="Fənn axtar"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
              />
            </label>
            <div className="wl-filters">
              <input
                placeholder="Qrup"
                aria-label="Qrup"
                value={group}
                onChange={(e) => setGroup(e.target.value)}
              />
              {[
                [lang, setLang, "Bütün dillər", items.map((i) => i.language)],
                [
                  type,
                  setType,
                  "Bütün dərs növləri",
                  items.map((i) => kind(i.column)),
                ],
              ].map((p, index) => {
                const [v, set, label, options] = p as [
                  string,
                  (v: string) => void,
                  string,
                  string[],
                ];
                return (
                  <select
                    aria-label={label}
                    value={v}
                    key={index}
                    onChange={(e) => set(e.target.value)}
                  >
                    <option value="">{label}</option>
                    {[...new Set(options)].map((o) => (
                      <option key={o}>{o}</option>
                    ))}
                  </select>
                );
              })}
              <select
                aria-label="Təyinat vəziyyəti"
                value={status}
                onChange={(e) => setStatus(e.target.value)}
              >
                <option value="">Bütün təyinatlar</option>
                <option value="free">Boş</option>
                <option value="partial">Qismən təyin edilib</option>
                <option value="assigned">Təyin edilib</option>
              </select>
            </div>
            <div className="wl-resource-list">
              {visible.map((i) => (
                <button
                  className="wl-item"
                  draggable={open}
                  onDragStart={(e) => {
                    setSelected(key(i));
                    e.dataTransfer.setData("text/plain", key(i));
                  }}
                  aria-pressed={selected === key(i)}
                  key={key(i)}
                  onClick={() => setSelected(key(i))}
                >
                  <GripVertical />
                  <span>
                    <b>{i.subject}</b>
                    <small>
                      {i.group} · {i.language} · {kind(i.column)}
                    </small>
                  </span>
                  <strong>{fmt(i.hours)} s.</strong>
                  {itemStatus(i) === "assigned" && (
                    <Check aria-label="Təyin edilib" />
                  )}
                  {itemStatus(i) === "partial" && (
                    <small>
                      {fmt(allocated.get(key(i)) ?? 0)} saat təyin edilib
                    </small>
                  )}
                </button>
              ))}
              {!visible.length && (
                <p className="wl-empty">Göstəriləcək yük yoxdur.</p>
              )}
            </div>
          </section>
          <section className="wl-pane">
            <h3>
              <UsersRound /> Müəllimlər
            </h3>
            <input
              aria-label="Müəllim axtar"
              placeholder="Müəllim axtar"
              value={person}
              onChange={(e) => setPerson(e.target.value)}
            />
            <div className="wl-resource-list">
              {list.map((t) => (
                <article
                  className="wl-teacher"
                  key={t.id}
                  data-over={over === t.id}
                  onDragOver={(e) => {
                    if (open && chosen) {
                      e.preventDefault();
                      setOver(t.id);
                    }
                  }}
                  onDragLeave={() => setOver("")}
                  onDrop={(e) => {
                    e.preventDefault();
                    setOver("");
                    if (
                      open &&
                      items.some(
                        (i) => key(i) === e.dataTransfer.getData("text/plain"),
                      )
                    ) {
                      propose(
                        t,
                        items.find(
                          (i) =>
                            key(i) === e.dataTransfer.getData("text/plain"),
                        )!,
                      );
                    }
                  }}
                >
                  <b className="wl-initials">
                    {t.firstName[0]}
                    {t.lastName[0]}
                  </b>
                  <div>
                    <button onClick={() => setDetails(t)}>
                      {t.firstName} {t.lastName}
                    </button>
                    <small>
                      {[t.position, t.academicDegree, t.academicTitle]
                        .filter(Boolean)
                        .join(" · ")}
                    </small>
                    {capacity(t, teacherLoad(t.id))}
                  </div>
                  <button
                    disabled={
                      !open ||
                      !chosen ||
                      (!partial && owners.get(selected) === t.id)
                    }
                    onClick={() => chosen && propose(t, chosen)}
                  >
                    Təyin et
                  </button>
                </article>
              ))}
              {!list.length && (
                <p className="wl-empty">Uyğun müəllim yoxdur.</p>
              )}
            </div>
          </section>
        </div>
      )}
      {view && (
        <div className="wl-pane">
          <h3>Müəllimlər üzrə yekun</h3>
          {people.map((t) => (
            <div className="wl-line" key={t.id}>
              <span>
                {t.firstName} {t.lastName}
              </span>
              <b>{fmt(teacherLoad(t.id))} saat</b>
            </div>
          ))}
        </div>
      )}
      <div className="wl-actions">
        <button disabled title="Təsdiqlənmiş avtomatik bölgü qaydası yoxdur.">
          Avtomatik bölgü
        </button>
        <button onClick={() => setReport(true)}>Bölgünü yoxla</button>
        <button
          className="wl-primary"
          disabled={!open || !dirty}
          onClick={async () => {
            const source = new Map(state.six.map((r) => [r.id, r.cells]));
            const assignments = assign.map((a) => {
              const value = source.get(a.rowId)?.[a.column];
              // Preserve the source decimal when a full load crosses the JSON boundary.
              return value && num(value) === a.hours
                ? { ...a, hours: value.replace(",", ".") }
                : a;
            });
            if (await commit("trial", { assignments })) guard(false);
          }}
        >
          Sınaq bölgüsünü saxla
        </button>
        <button
          disabled={!state.assignments.length || dirty}
          onClick={exportFile}
        >
          <Download />
          Excel ixracı
        </button>
        <button disabled title={missing3}>
          Bölgünü təsdiqlə
        </button>
      </div>
      {target && chosen && (
        <Dialog title="Yükün təyinatını təsdiqlə" close={() => setTarget(null)}>
          <p>
            {chosen.subject} · {chosen.group} · {kind(chosen.column)}
          </p>
          {partial && (
            <label>
              Təyin edilən saat
              <input
                type="number"
                min="0"
                max={chosen.hours - otherHours}
                step="any"
                value={hours}
                onChange={(e) => setHours(e.target.value)}
              />
            </label>
          )}
          <p>
            {target.firstName} {target.lastName}: {fmt(teacherLoad(target.id))}{" "}
            → <b>{fmt(projected)} saat</b>
          </p>
          {capacity(target, projected)}
          {!partial && owners.has(selected) && (
            <p>Əvvəlki təyinat bu müəllimə keçiriləcək.</p>
          )}
          <footer>
            <button onClick={() => setTarget(null)}>Ləğv et</button>
            <button
              className="wl-primary"
              disabled={!valid}
              onClick={() => {
                replace([
                  ...assign.filter(
                    (a) =>
                      key(a) !== selected ||
                      (partial && a.teacherId !== target.id),
                  ),
                  {
                    rowId: chosen.rowId,
                    column: chosen.column,
                    teacherId: target.id,
                    hours: amount,
                  },
                ]);
                setTarget(null);
              }}
            >
              Təyin et
            </button>
          </footer>
        </Dialog>
      )}
      {details && (
        <Dialog
          drawer
          title={details.firstName + " " + details.lastName}
          close={() => setDetails(null)}
        >
          <p>{fmt(teacherLoad(details.id))} saat təyin edilib.</p>
          {assign
            .filter((a) => a.teacherId === details.id)
            .map((a) => {
              const i = items.find((i) => key(i) === key(a));
              return (
                <div className="wl-line" key={key(a)}>
                  <span>
                    {i?.subject} · {i?.group} · {kind(a.column)} ·{" "}
                    {fmt(a.hours)} saat
                  </span>
                  <button
                    disabled={!open}
                    onClick={() =>
                      replace(
                        assign.filter(
                          (b) =>
                            key(b) !== key(a) || b.teacherId !== a.teacherId,
                        ),
                      )
                    }
                  >
                    Çıxar
                  </button>
                </div>
              );
            })}
        </Dialog>
      )}
      {report && (
        <Dialog title="Bölgünün yoxlanması" close={() => setReport(false)}>
          <p>
            {used < total
              ? fmt(total - used) + " saat bölüşdürülməyib."
              : "Bölüşdürülməmiş yük yoxdur."}
          </p>
          <p>{missing3} Rəsmi təsdiq bağlıdır.</p>
        </Dialog>
      )}
    </>
  );
}
