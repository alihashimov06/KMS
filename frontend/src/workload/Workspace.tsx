import { useEffect, useRef, useState } from "react";
import {
  Link,
  useLocation,
  useNavigate,
  useSearchParams,
} from "react-router-dom";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  AlertTriangle,
  ArrowLeft,
  ArrowRight,
  Check,
  CheckCircle2,
  ChevronRight,
  Download,
  FileSpreadsheet,
  FileText,
  GitCompareArrows,
  History,
  Layers3,
  LoaderCircle,
  LockKeyhole,
  Save,
  Search,
  ShieldCheck,
  UploadCloud,
  UsersRound,
} from "lucide-react";
import { api, apiResponse, ApiError, errorText } from "../session";
import { useDepartments } from "../useDepartments";
import { loadPages } from "../loadPages";
import { Failure } from "../common";
import { Dialog } from "./Dialog";
import { Grid } from "./Grid";
import { AllocationPage } from "./Allocation";
import {
  actions,
  date,
  download,
  fmt,
  labels2,
  labels6,
  missing3,
  pages,
  total,
  distributableHours,
  type Commit,
  type Revision,
  type Row,
  type Source,
  type State,
  type WorkspaceData,
} from "./model";
import "./workload.css";

interface Year {
  id: string;
  name: string;
  isReadOnly: boolean;
}
const icons = [FileText, FileSpreadsheet, Layers3, UsersRound];
const descriptions = [
  "Dekanlığın tədris tapşırığı, qruplar və auditoriya saatları.",
  "Kafedranın fənlər və dərs növləri üzrə hesablanmış yükü.",
  "Rəsmi şablon üzrə fərdi yükün hazırlanması.",
  "Tədris yükünün müəllimlər arasında bölüşdürülməsi.",
];
const explain = (e: unknown) =>
  e instanceof ApiError
    ? e.detail ||
      (e.status === 404
        ? "Bu tədris ili və ya modul xidməti tapılmadı."
        : e.status === 409
          ? "Versiya və ya tədris ilinin vəziyyəti dəyişib. Son versiyanı açın."
          : errorText(e))
    : "Serverlə əlaqə qurulmadı. Yenidən cəhd edin.";
function Skeleton() {
  return (
    <div className="wl-skeleton" role="status" aria-label="Məlumatlar yüklənir">
      <i />
      <i />
      <i />
    </div>
  );
}
function Metrics({ items }: { items: [string, string][] }) {
  return (
    <div className="wl-stats">
      {items.map(([name, value]) => (
        <div key={name}>
          <small>{name}</small>
          <strong>{value}</strong>
        </div>
      ))}
    </div>
  );
}
export default function Workspace() {
  const years = useQuery({
    queryKey: ["plan-years"],
    queryFn: () => loadPages<Year>("academic-years"),
  });
  const departments = useDepartments();
  const [params, setParams] = useSearchParams();
  const year =
    years.data?.find((y) => y.id === params.get("year")) ??
    years.data?.find((y) => !y.isReadOnly) ??
    years.data?.[0];
  const term = params.get("term") === "spring" ? "spring" : "autumn",
    level = params.get("level") === "m" ? "m" : "b";
  const page = useLocation().pathname.split("/")[2] ?? "";
  const [dirty, guard] = useState(false),
    [destination, setDestination] = useState("");
  const navigate = useNavigate();
  useEffect(() => {
    if (!dirty) return;
    const originalIndex = window.history.state?.idx;
    const pop = (e: PopStateEvent) => {
      if (
        typeof originalIndex !== "number" ||
        typeof e.state?.idx !== "number" ||
        originalIndex === e.state.idx
      )
        return;
      e.stopImmediatePropagation();
      setDestination(location.pathname + location.search + location.hash);
      window.history.go(originalIndex - e.state.idx);
    };
    const unload = (e: BeforeUnloadEvent) => {
      e.preventDefault();
      e.returnValue = "";
    };
    const click = (e: MouseEvent) => {
      const a = (e.target as HTMLElement)?.closest("a[href]");
      if (
        a instanceof HTMLAnchorElement &&
        a.origin === location.origin &&
        a.href !== location.href &&
        !e.metaKey &&
        !e.ctrlKey
      ) {
        e.preventDefault();
        e.stopPropagation();
        setDestination(a.pathname + a.search);
      }
    };
    window.addEventListener("beforeunload", unload);
    window.addEventListener("popstate", pop, true);
    document.addEventListener("click", click, true);
    return () => {
      window.removeEventListener("beforeunload", unload);
      window.removeEventListener("popstate", pop, true);
      document.removeEventListener("click", click, true);
    };
  }, [dirty]);
  function context(k: string, v: string) {
    const p = new URLSearchParams(params);
    p.set(k, v);
    if (dirty) setDestination(location.pathname + "?" + p);
    else setParams(p);
  }
  return (
    <section className="wl">
      <div className="wl-heading">
        <div>
          <div className="wl-crumb">
            <Layers3 size={15} /> Akademik idarəetmə <ChevronRight size={13} />{" "}
            İş yükü
          </div>
          <h1>
            {page
              ? (pages.find(([k]) => k === page)?.[1] ?? "Səhifə tapılmadı")
              : "İş yükünün bölüşdürülməsi"}
          </h1>
        </div>
        <div className="wl-context">
          <label>
            Tədris ili
            <select
              value={year?.id ?? ""}
              onChange={(e) => context("year", e.target.value)}
            >
              {years.data?.map((y) => (
                <option value={y.id} key={y.id}>
                  {y.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            Semestr
            <select
              value={term}
              onChange={(e) => context("term", e.target.value)}
            >
              <option value="autumn">Payız</option>
              <option value="spring">Yaz</option>
            </select>
          </label>
          <label>
            Təhsil səviyyəsi
            <select
              value={level}
              onChange={(e) => context("level", e.target.value)}
            >
              <option value="b">Bakalavr</option>
              <option value="m">Magistratura</option>
            </select>
          </label>
        </div>
      </div>
      {years.isError ? (
        <Failure error={years.error} retry={years.refetch} />
      ) : !years.data ? (
        <Skeleton />
      ) : !year ? (
        <p className="wl-empty">Kafedra üçün tədris ili yaradılmayıb.</p>
      ) : (
        <Period
          key={[year.id, term, level].join("-")}
          path={"workload/" + year.id + "/" + term + "/" + level}
          page={page}
          year={year}
          term={term}
          level={level}
          department={departments.data?.items[0]?.name ?? "Kafedra"}
          guard={guard}
        />
      )}
      {destination && (
        <Dialog
          title="Saxlanmamış dəyişikliklər var"
          close={() => setDestination("")}
        >
          <p>Dəyişiklikləri saxlamadan səhifədən çıxılsın?</p>
          <footer>
            <button onClick={() => setDestination("")}>Burada qal</button>
            <button
              className="wl-danger"
              onClick={() => {
                guard(false);
                setDestination("");
                navigate(destination);
              }}
            >
              Saxlamadan çıx
            </button>
          </footer>
        </Dialog>
      )}
    </section>
  );
}
type PeriodProps = {
  path: string;
  page: string;
  year: Year;
  term: string;
  level: string;
  department: string;
  guard: (v: boolean) => void;
};
function Period(props: PeriodProps) {
  const { path, page, guard } = props,
    client = useQueryClient(),
    key = ["workload", path],
    query = useQuery({
      queryKey: key,
      queryFn: () => api<WorkspaceData>(path),
      refetchOnWindowFocus: false,
      retry: false,
    });
  const [busy, setBusy] = useState(false),
    [notice, setNotice] = useState(""),
    [error, setError] = useState("");
  const pending = useRef(false);
  const commit: Commit = async (action, body = {}) => {
    if (!query.data || pending.current) return false;
    pending.current = true;
    setBusy(true);
    setError("");
    setNotice("");
    try {
      const saved = await api<{ state: State; version: number }>(
        body instanceof FormData
          ? path + "/import?version=" + query.data.version
          : path,
        "POST",
        body instanceof FormData
          ? body
          : { action, version: query.data.version, ...body },
      );
      guard(false);
      client.setQueryData<WorkspaceData>(key, (prev) => ({
        ...saved,
        history: prev?.history ?? [],
      }));
      await query.refetch();
      setNotice(actions[action] + ".");
      return true;
    } catch (e) {
      setError(explain(e));
      return false;
    } finally {
      pending.current = false;
      setBusy(false);
    }
  };
  return (
    <>
      {error && (
        <div className="wl-note error" role="alert">
          {error}
          <button onClick={() => query.refetch()}>Son versiyanı oxu</button>
        </div>
      )}
      {busy && (
        <p className="wl-message" role="status">
          <LoaderCircle className="wl-spin" />
          Əməliyyat icra edilir…
        </p>
      )}
      {notice && (
        <div className="wl-message" role="status">
          <CheckCircle2 />
          {notice}
          <button aria-label="Bildirimi bağla" onClick={() => setNotice("")}>
            ×
          </button>
        </div>
      )}
      {query.isError ? (
        <div className="wl-note error" role="alert">
          {explain(query.error)}
          <button onClick={() => query.refetch()}>Yenidən cəhd et</button>
        </div>
      ) : !query.data ? (
        <Skeleton />
      ) : (
        <Pages
          key={path + page + query.data.version}
          {...props}
          busy={busy}
          data={query.data}
          commit={commit}
          fail={setError}
        />
      )}
    </>
  );
}
type PageProps = PeriodProps & {
  busy: boolean;
  data: WorkspaceData;
  commit: Commit;
  fail: (v: string) => void;
};
function Pages({
  data,
  page,
  year,
  department,
  term,
  level,
  path,
  commit,
  busy,
  guard,
  fail,
}: PageProps) {
  const { state: s, history, version } = data,
    navigate = useNavigate(),
    [params] = useSearchParams();
  const suffix = params.size ? "?" + params : "",
    href = (k: string) => "/workload" + (k ? "/" + k : "") + suffix;
  const [draft, setDraft] = useState<Row[]>(
      page === "forma-6" ? s.six : s.rows,
    ),
    [dirty, setDirty] = useState(false);
  const [fund, setFund] = useState(s.fund?.toString() ?? "");
  const [dialog, setDialog] = useState(""),
    [split, setSplit] = useState(false),
    [previous, setPrevious] = useState<WorkspaceData | null>(null),
    [query, setQuery] = useState("");
  const [staged, setStaged] = useState<{ rows: Row[]; file: Source } | null>(
      null,
    ),
    [working, work] = useState(false),
    [drag, setDrag] = useState(false);
  const [sourceRows, setSourceRows] = useState<Row[] | null>(null);
  const fileInput = useRef<HTMLInputElement>(null);
  const pendingFile = useRef<File | null>(null);
  const editable = !year.isReadOnly && !busy && !working;
  const stage = s.sixChecked ? 2 : s.checked ? 1 : 0,
    steps = pages.slice(1, 5);
  const stageLabels = [
    s.checked ? "Yoxlanılıb" : s.rows.length ? "Qaralama" : "Başlanmayıb",
    s.review
      ? "Yenidən yoxlanmalıdır"
      : s.sixChecked
        ? "Yoxlanılıb"
        : s.converted
          ? "Yoxlama gözləyir"
          : "Gözləyir",
    "Şablon gözlənilir",
    s.review && s.assignments.length
      ? "Yenidən yoxlanmalıdır"
      : s.assignments.length
        ? "Sınaq bölgüsü saxlanılıb"
        : "Gözləyir",
  ];
  const lock = (i: number) =>
    i === 1 && !s.checked && !s.converted
      ? "Əvvəl Forma 2 yoxlanmalıdır."
      : i >= 2
        ? missing3
        : "";
  function update(rows: Row[]) {
    setDraft(rows);
    setDirty(true);
    guard(true);
  }
  async function upload(file: File) {
    if (!editable) return;
    if (!/\.docx?$/i.test(file.name) || file.size > 10_000_000) {
      fail("10 MB-a qədər DOC və ya DOCX faylı seçin.");
      return;
    }
    work(true);
    fail("");
    try {
      const body = new FormData();
      body.set("file", file);
      setStaged(await api(path + "/import", "POST", body));
      pendingFile.current = file;
      setDialog("import");
    } catch (e) {
      fail(explain(e));
    } finally {
      work(false);
      if (fileInput.current) fileInput.current.value = "";
    }
  }
  async function exportFile(form: string, v = version) {
    try {
      const response = await apiResponse(
        path + "/export/" + form + "?version=" + v,
      );
      download(
        await response.blob(),
        form === "annual"
          ? "KMS-Forma6-" + year.name.replaceAll("/", "-") + ".xlsx"
          : "KMS-" + form + "-" + term + "-v" + v + ".xlsx",
      );
    } catch (e) {
      fail(explain(e));
    }
  }
  async function revision(v: number, mode: string) {
    try {
      setPrevious(await api<WorkspaceData>(path + "?version=" + v));
      setDialog(mode);
    } catch (e) {
      fail(explain(e));
    }
  }
  async function showSource() {
    if (!s.file) return;
    work(true);
    try {
      setSourceRows(await api<Row[]>(path + "/source/" + s.file.id + "/rows"));
      setDialog("source");
    } catch (e) {
      fail(explain(e));
    } finally {
      work(false);
    }
  }
  const save = () =>
    commit(page === "forma-6" ? "edit6" : "edit", {
      rows: draft,
      fileId: s.file?.id,
      fund: fund === "" ? null : Number(fund),
    });
  const hours = s.converted ? fmt(total(s.six)) + " saat" : "—";
  const assigned = s.assignments.reduce((n, a) => n + a.hours, 0);
  const stageEvents = [
    ["import", "edit", "validate2"],
    ["convert", "validate6", "edit6"],
    [],
    ["trial"],
  ];
  const langMap = new Map(s.rows.map((r) => [r.id, r.cells[1]]));
  const warnings = s.rows.filter(
    (r) =>
      numValue(r.cells[8]) > 0 ||
      numValue(r.cells[9]) > 0 ||
      (numValue(r.cells[4]) > 0 &&
        [5, 6, 7].every((i) => numValue(r.cells[i]) === 0)),
  );
  const check = () => setDialog("validation");
  function historyRows(list: Revision[], short: boolean) {
    return (
      <div className="wl-history">
        {list.map((r) => (
          <div key={r.version}>
            <span className="wl-event-icon">
              <History size={16} />
            </span>
            <span>
              <b>{actions[r.operation] ?? r.operation}</b>
              <small>
                {r.actor} · {date(r.at)}
              </small>
            </span>
            <span>v{r.version}</span>
            {!short && (
              <>
                <small>
                  {year.name} · {term === "spring" ? "Yaz" : "Payız"} ·{" "}
                  {fmt(r.hours)} saat ·{" "}
                  {r.review
                    ? "Yenidən yoxlanmalıdır"
                    : r.assignedHours
                      ? "Sınaq bölgüsü"
                      : "Bölüşdürülməyib"}
                  {r.assignedHours > 0 &&
                    " · " + fmt(r.assignedHours) + " saat təyin edilib"}{" "}
                  · Rəsmi təsdiq yoxdur
                </small>
                <button onClick={() => revision(r.version, "revision")}>
                  Ətraflı bax
                </button>
                <button onClick={() => revision(r.version, "diff")}>
                  Müqayisə et
                </button>
                <button
                  disabled={year.isReadOnly || r.version === version}
                  onClick={() => revision(r.version, "restore")}
                >
                  Bərpa et
                </button>
              </>
            )}
          </div>
        ))}
        {!list.length && (
          <p className="wl-empty">Göstəriləcək əməliyyat yoxdur.</p>
        )}
      </div>
    );
  }
  return (
    <>
      <nav className="wl-steps" aria-label="İş yükü mərhələləri">
        {steps.map(([k, label], i) => {
          const blocked = lock(i),
            done = i === 0 ? s.checked : i === 1 ? s.sixChecked : false,
            review =
              s.review && (i === 1 || (i === 3 && s.assignments.length > 0));
          return (
            <button
              key={k}
              disabled={!!blocked}
              title={blocked || stageLabels[i]}
              aria-current={page === k ? "step" : undefined}
              data-state={
                review
                  ? "review"
                  : done
                    ? "done"
                    : i === stage
                      ? "current"
                      : "pending"
              }
              onClick={() => {
                if (dirty) setDialog("leave:" + k);
                else navigate(href(k));
              }}
            >
              <i>{review ? <AlertTriangle /> : done ? <Check /> : i + 1}</i>
              <span>{label}</span>
              {i < 3 && <ChevronRight className="wl-next" />}
            </button>
          );
        })}
      </nav>
      {year.isReadOnly && (
        <div className="wl-note">
          <LockKeyhole />
          Tədris ili bağlıdır. Məlumatlara baxış açıqdır.
        </div>
      )}
      {page === "" ? (
        <>
          <div className="wl-section-title">
            <div>
              <h2>Ümumi baxış</h2>
              <p>
                {department} · {year.name} ·{" "}
                {level === "b" ? "Bakalavr" : "Magistratura"}
              </p>
            </div>
            <small>
              {history[0]
                ? "Son dəyişiklik · " + date(history[0].at)
                : "Hələ dəyişiklik yoxdur"}
            </small>
          </div>
          <Metrics
            items={[
              ["Ümumi tədris yükü", hours],
              [
                "Bölüşdürülmüş yük (sınaq)",
                s.converted ? fmt(assigned) + " saat" : "—",
              ],
              [
                "Bölüşdürülməmiş yük (sınaq)",
                s.converted
                  ? fmt(distributableHours(s.six) - assigned) + " saat"
                  : "—",
              ],
              ["Tamamlanmış mərhələ", stage + " / 4"],
            ]}
          />
          <div className="wl-section-title">
            <h3>İşin gedişi</h3>
            <small>Cari mərhələ · {steps[stage][1]}</small>
          </div>
          <div className="wl-cards">
            {steps.map(([k, label], i) => {
              const Icon = icons[i],
                last = history.find((r) =>
                  stageEvents[i].includes(r.operation),
                );
              return (
                <article key={k}>
                  <div className="wl-card-top">
                    <Icon />
                    <small>0{i + 1}</small>
                  </div>
                  <h3>{label}</h3>
                  <p>{descriptions[i]}</p>
                  <b
                    className={
                      "wl-status " + (s.review && i === 1 ? "warning" : "")
                    }
                  >
                    {stageLabels[i]}
                  </b>
                  {last && <small>{date(last.at)}</small>}
                  {lock(i) && !(i === 3 && s.sixChecked) ? (
                    <button disabled title={lock(i)}>
                      {i === 2 ? "Şablon gözlənilir" : "Mərhələ bağlıdır"}
                    </button>
                  ) : (
                    <Link to={href(k)}>
                      {i === 0
                        ? "Tapşırığı aç"
                        : i === 1 && s.converted
                          ? "Cədvələ bax"
                          : i === 3
                            ? "Sınaq bölgüsünə bax"
                            : "Mərhələyə bax"}
                      <ArrowRight />
                    </Link>
                  )}
                </article>
              );
            })}
          </div>
          <div className="wl-section-title">
            <h3>Son əməliyyatlar</h3>
            <Link to={href("tarixce")}>
              Bütün tarixçə <ArrowRight />
            </Link>
          </div>
          {historyRows(history.slice(0, 5), true)}
        </>
      ) : page === "forma-2" ? (
        <>
          <input
            className="wl-fileinput"
            ref={fileInput}
            type="file"
            accept=".doc,.docx"
            aria-label="Forma 2 sənədini seç"
            onChange={(e) => {
              if (e.target.files?.[0]) void upload(e.target.files[0]);
            }}
          />
          {s.file ? (
            <div className="wl-filebar">
              <FileText />
              <div>
                <b>{s.file.name}</b>
                <small>
                  {fmt(s.file.size / 1024)} KB · {s.rows.length} sətir
                </small>
              </div>
              <button
                disabled={!editable}
                onClick={() => fileInput.current?.click()}
              >
                Əvəz et
              </button>
              <button disabled={!editable} onClick={() => setDialog("remove")}>
                Sil
              </button>
            </div>
          ) : (
            <div
              className="wl-upload"
              data-over={drag}
              onDragOver={(e) => {
                e.preventDefault();
                setDrag(true);
              }}
              onDragLeave={() => setDrag(false)}
              onDrop={(e) => {
                e.preventDefault();
                setDrag(false);
                const f = e.dataTransfer.files[0];
                if (f) void upload(f);
              }}
            >
              <div className="wl-upload-icon">
                <UploadCloud />
              </div>
              <div>
                <h3>Dekanlığın tədris tapşırığı</h3>
                <p>
                  Word sənədini buraya sürükləyin · DOC və ya DOCX, 10 MB-a
                  qədər
                </p>
              </div>
              <button
                className="wl-primary"
                disabled={!editable}
                onClick={() => fileInput.current?.click()}
              >
                Sənəd seç
              </button>
            </div>
          )}
          {working && (
            <p role="status">
              <LoaderCircle className="wl-spin" /> Sənəd oxunur…
            </p>
          )}
          <div className="wl-section-title">
            <h3>Tədris tapşırığının sətirləri</h3>
            <small>
              {dirty ? "Saxlanmamış dəyişikliklər" : stageLabels[0]}
            </small>
          </div>
          <Grid
            rows={draft}
            baseline={s.rows}
            change={update}
            readOnly={!editable}
            extra={
              <>
                <button disabled={!s.file || working} onClick={showSource}>
                  <FileText />
                  Sənədə bax
                </button>
                <button
                  disabled={!version || dirty}
                  onClick={() => setDialog("export")}
                >
                  <Download />
                  Excel ixracı
                </button>
              </>
            }
          />
          <div className="wl-actions">
            <Link to={href("")}>
              <ArrowLeft />
              Geri
            </Link>
            <button disabled={!editable || !dirty} onClick={save}>
              <Save />
              Yadda saxla
            </button>
            <button
              disabled={!editable || dirty || !draft.length}
              onClick={check}
            >
              <ShieldCheck />
              Məlumatları yoxla
            </button>
            <button
              className="wl-primary"
              disabled={!editable || dirty || !s.checked}
              onClick={() => setDialog("convert")}
            >
              Forma 6-ya çevir <ArrowRight />
            </button>
          </div>
        </>
      ) : page === "forma-6" ? (
        <>
          <Metrics
            items={[
              ["Ümumi tədris yükü", hours],
              [
                "Bölüşdürülən yük",
                s.converted ? fmt(distributableHours(s.six)) + " saat" : "—",
              ],
              [
                "Saat hesabı fondu",
                s.fund == null ? "Təyin edilməyib" : fmt(s.fund) + " saat",
              ],
              [
                "Yoxlanılmalı məlumatlar",
                s.review
                  ? "Mənbə dəyişib"
                  : s.sixChecked
                    ? "Yoxlanılıb"
                    : stageLabels[1],
              ],
            ]}
          />
          {s.converted && (
            <div className="wl-filters">
              <label>
                Saat hesabı fondunda saxlanılan yük
                <input
                  type="number"
                  step="any"
                  min="0"
                  value={fund}
                  readOnly={!editable || s.review}
                  placeholder="Təyin edilməyib"
                  onChange={(e) => {
                    setFund(e.target.value);
                    setDirty(true);
                    guard(true);
                  }}
                />
              </label>
            </div>
          )}
          {s.review && (
            <p className="wl-note warning">
              <AlertTriangle />
              Forma 2 dəyişib. Forma 6-nı yenidən hesablayın.
            </p>
          )}
          {!s.converted ? (
            <div className="wl-empty">
              <FileSpreadsheet />
              <h3>Forma 6 hələ hazırlanmayıb</h3>
              <p>
                Seçilmiş semestrin tədris tapşırığını yoxladıqdan sonra çevirmə
                açılır.
              </p>
            </div>
          ) : (
            <>
              <div className="wl-section-title">
                <h3>Kafedranın tədris yükü</h3>
                <button aria-pressed={split} onClick={() => setSplit(!split)}>
                  <GitCompareArrows />
                  Mənbə ilə müqayisə et
                </button>
              </div>
              <div className={split ? "wl-comparison" : ""}>
                {split && (
                  <div>
                    <h4>Forma 2 · mənbə</h4>
                    <Grid rows={s.rows} readOnly />
                  </div>
                )}
                <div>
                  {split && <h4>Forma 6 · nəticə</h4>}
                  <Grid
                    rows={draft}
                    six
                    baseline={s.six}
                    languageOf={(id) => langMap.get(id) ?? ""}
                    change={update}
                    readOnly={!editable || s.review}
                    extra={
                      <button onClick={() => setDialog("changes")}>
                        Dəyişikliklər
                      </button>
                    }
                  />
                </div>
              </div>
            </>
          )}
          <div className="wl-actions">
            <Link to={href("forma-2")}>
              <ArrowLeft />
              Forma 2-yə qayıt
            </Link>
            <button
              disabled={!editable || dirty || !s.checked}
              onClick={() => setDialog("convert")}
            >
              Yenidən hesabla
            </button>
            <button disabled={!editable || !dirty} onClick={save}>
              Yadda saxla
            </button>
            <button
              disabled={!editable || dirty || s.review || !s.converted}
              onClick={check}
            >
              Məlumatları yoxla
            </button>
            <button
              disabled={!s.converted || dirty}
              onClick={() => setDialog("export")}
            >
              <Download />
              Excel ixracı
            </button>
            <button disabled title={missing3}>
              Forma 3-ə çevir
            </button>
          </div>
        </>
      ) : page === "forma-3" ? (
        <>
          <div className="wl-filebar">
            <FileText />
            <div>
              <b>Forma 3 · rəsmi sənəd</b>
              <small>Şablon gözlənilir</small>
            </div>
          </div>
          <section className="wl-empty wl-placeholder">
            <LockKeyhole />
            <h2>Forma 3 şablonu gözlənilir</h2>
            <p>
              {missing3} Sütunlar və yoxlama qaydaları nümunə alındıqdan sonra
              əlavə ediləcək.
            </p>
          </section>
          <div className="wl-note">
            <ShieldCheck />
            Yoxlama üçün rəsmi sənəd tələb olunur.
          </div>
          <div className="wl-actions">
            <Link to={href("forma-6")}>
              <ArrowLeft />
              Forma 6-ya qayıt
            </Link>
            <button disabled title={missing3}>
              Bölgüyə ötür
            </button>
          </div>
        </>
      ) : page === "bolgu" ? (
        <AllocationPage
          state={s}
          path={path}
          commit={commit}
          readonly={year.isReadOnly}
          busy={busy}
          exportFile={() => exportFile("allocation")}
          guard={(v) => {
            setDirty(v);
            guard(v);
          }}
        />
      ) : page === "tarixce" ? (
        <>
          <div className="wl-section-title">
            <h2>Versiyalar və əməliyyatlar</h2>
            <label className="wl-search">
              <Search />
              <input
                aria-label="Tarixçədə axtar"
                placeholder="İstifadəçi və ya əməliyyat"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
              />
            </label>
          </div>
          {historyRows(
            history.filter((r) =>
              (r.actor + " " + actions[r.operation] + " v" + r.version)
                .toLocaleLowerCase("az")
                .includes(query.toLocaleLowerCase("az")),
            ),
            false,
          )}
        </>
      ) : (
        <p>
          Səhifə tapılmadı. <Link to={href("")}>Ümumi baxışa qayıt</Link>
        </p>
      )}
      {dialog && (
        <Dialog
          title={
            dialog === "import"
              ? "İdxal nəticəsini təsdiqlə"
              : dialog === "validation"
                ? "Məlumatların yoxlanması"
                : dialog === "convert"
                  ? "Forma 6-ya çevirmə"
                  : dialog === "remove"
                    ? "Mənbə və sətirlər silinsin?"
                    : dialog === "export"
                      ? "Excel ixracı"
                      : dialog === "source"
                        ? "Mənbə sənədi"
                        : dialog === "restore"
                          ? "Versiyanı bərpa et"
                          : dialog.startsWith("leave:")
                            ? "Saxlanmamış dəyişikliklər"
                            : dialog === "revision"
                              ? "Versiyanın detalları"
                              : "Dəyişikliklər"
          }
          drawer={["changes", "diff", "revision"].includes(dialog)}
          busy={busy}
          close={() => setDialog("")}
        >
          {dialog === "import" && staged && (
            <>
              <p>
                <b>{staged.file.name}</b> · {fmt(staged.file.size / 1024)} KB
              </p>
              <p>
                Seçilmiş semestrdən {staged.rows.length} sətir oxundu. Tədris
                ilini və təhsil səviyyəsini təsdiqləyin: {year.name},{" "}
                {level === "b" ? "bakalavr" : "magistratura"}. Cari cədvəl əvəz
                ediləcək.
              </p>
              <p>
                {
                  new Set(staged.rows.map((r) => r.lecture).filter(Boolean))
                    .size
                }{" "}
                birləşdirilmiş mühazirə aşkarlandı.
              </p>
              <details>
                <summary>İdxal ediləcək sətirlərə bax</summary>
                <Grid rows={staged.rows} readOnly />
              </details>
              <footer>
                <button
                  disabled={busy}
                  className="wl-primary"
                  onClick={async () => {
                    if (pendingFile.current) {
                      const body = new FormData();
                      body.set("file", pendingFile.current);
                      setDialog("");
                      await commit("import", body);
                    }
                  }}
                >
                  İdxalı saxla
                </button>
              </footer>
            </>
          )}
          {dialog === "validation" && (
            <>
              <p>
                {(page === "forma-2" ? s.rows : s.six).length} sətir yoxlanacaq.
                Mənbə və patok əlaqələri saxlanılır.
              </p>
              {warnings.length > 0 && (
                <details>
                  <summary>
                    {warnings.length} sətirdə əlavə yük kateqoriyasını yoxlayın
                  </summary>
                  {warnings.map((r) => (
                    <p key={r.id}>
                      {r.source} · {r.cells[3]} · {r.cells[0]}
                    </p>
                  ))}
                </details>
              )}
              <footer>
                <button
                  className="wl-primary"
                  disabled={busy}
                  onClick={async () => {
                    setDialog("");
                    await commit(
                      page === "forma-2" ? "validate2" : "validate6",
                    );
                  }}
                >
                  Yoxlamanı başlat
                </button>
              </footer>
            </>
          )}
          {dialog === "convert" && (
            <>
              <p>
                {s.rows.length} mənbə sətri əsasında Forma 6 hazırlanacaq. Patok
                mühazirəsi yalnız bir dəfə hesablanır.
              </p>
              {s.converted && (
                <p>
                  Cari Forma 6 düzəlişləri və sınaq təyinatları əvəz olunacaq.
                  Əvvəlki versiya tarixçədə qalır.
                </p>
              )}
              <footer>
                <button onClick={() => setDialog("")}>Ləğv et</button>
                <button
                  className="wl-primary"
                  disabled={busy}
                  onClick={async () => {
                    setDialog("");
                    if (await commit("convert")) navigate(href("forma-6"));
                  }}
                >
                  Çevirməni təsdiqlə
                </button>
              </footer>
            </>
          )}
          {dialog === "remove" && (
            <>
              <p>
                Cari tapşırıq silinəcək. Əvvəlki versiyaya tarixçədən baxa
                bilərsiniz.
              </p>
              <footer>
                <button onClick={() => setDialog("")}>Ləğv et</button>
                <button
                  className="wl-danger"
                  disabled={busy}
                  onClick={() => commit("edit", { rows: [], fileId: null })}
                >
                  Sil
                </button>
              </footer>
            </>
          )}
          {dialog === "export" && (
            <>
              <p>
                {year.name} · {page === "forma-2" ? "Forma 2" : "Forma 6"} ·
                bütün saxlanmış sətirlər və mənbə istinadları · v{version}
              </p>
              <footer>
                {page === "forma-6" && (
                  <button
                    onClick={() => {
                      setDialog("");
                      void exportFile("annual");
                    }}
                  >
                    İllik Forma 6-nı endir
                  </button>
                )}
                <button
                  className="wl-primary"
                  onClick={() => {
                    setDialog("");
                    void exportFile(page === "forma-2" ? "2" : "6");
                  }}
                >
                  Excel faylını endir
                </button>
              </footer>
            </>
          )}
          {dialog === "source" && sourceRows && s.file && (
            <>
              <p>{s.file.name} · orijinal sənədin cədvəl görünüşü</p>
              <Grid rows={sourceRows} readOnly />
              <footer>
                <button
                  onClick={async () => {
                    try {
                      download(
                        await (
                          await apiResponse(path + "/source/" + s.file!.id)
                        ).blob(),
                        s.file!.name,
                      );
                    } catch (e) {
                      fail(explain(e));
                    }
                  }}
                >
                  Orijinal sənədi endir
                </button>
              </footer>
            </>
          )}
          {dialog === "restore" && previous && (
            <>
              <p>
                v{previous.version} yeni versiya kimi bərpa ediləcək. Asılı
                mərhələlər yenidən yoxlanmalıdır.
              </p>
              <footer>
                <button onClick={() => setDialog("")}>Ləğv et</button>
                <button
                  className="wl-primary"
                  disabled={busy}
                  onClick={() =>
                    commit("restore", { restoreVersion: previous.version })
                  }
                >
                  Bərpanı təsdiqlə
                </button>
              </footer>
            </>
          )}
          {dialog === "revision" && previous && (
            <>
              <p>
                v{previous.version} · {previous.state.rows.length} mənbə sətri ·{" "}
                {fmt(total(previous.state.six))} saat
              </p>
              <Grid rows={previous.state.rows} readOnly />
              <footer>
                <button onClick={() => exportFile("2", previous.version)}>
                  Forma 2-ni endir
                </button>
                {previous.state.converted && (
                  <button onClick={() => exportFile("6", previous.version)}>
                    Forma 6-nı endir
                  </button>
                )}
              </footer>
            </>
          )}
          {dialog === "changes" && (
            <Diff before={s.six} after={draft} labels={labels6} />
          )}
          {dialog === "diff" && previous && (
            <>
              <h3>
                Forma 2 · v{previous.version} → v{version}
              </h3>
              <Diff
                before={previous.state.rows}
                after={s.rows}
                labels={labels2}
              />
              <h3>Forma 6</h3>
              <Diff
                before={previous.state.six}
                after={s.six}
                labels={labels6}
              />
              <p>
                Sınaq təyinatları: {previous.state.assignments.length} →{" "}
                {s.assignments.length}
              </p>
            </>
          )}
          {dialog.startsWith("leave:") && (
            <>
              <p>Dəyişikliklər hələ saxlanmayıb.</p>
              <footer>
                <button onClick={() => setDialog("")}>Burada qal</button>
                <button
                  onClick={() => {
                    guard(false);
                    navigate(href(dialog.slice(6)));
                  }}
                >
                  Saxlamadan çıx
                </button>
              </footer>
            </>
          )}
        </Dialog>
      )}
    </>
  );
}
function numValue(v: string) {
  return Number(v?.replace(",", ".")) || 0;
}
function Diff({
  before,
  after,
  labels,
}: {
  before: Row[];
  after: Row[];
  labels: string[];
}) {
  const originals = new Map(before.map((r) => [r.id, r])),
    ids = new Set(after.map((r) => r.id));
  const changes = after.flatMap((r) => {
    const old = originals.get(r.id);
    return old
      ? r.cells.flatMap((v, i) =>
          v === old.cells[i]
            ? []
            : [
                r.source +
                  " · " +
                  labels[i] +
                  " · " +
                  (old.cells[i] || "—") +
                  " → " +
                  (v || "—"),
              ],
        )
      : [r.source + " · Sətir əlavə edilib"];
  });
  before
    .filter((r) => !ids.has(r.id))
    .forEach((r) => changes.push(r.source + " · Sətir çıxarılıb"));
  return changes.length ? (
    <ul>
      {changes.map((s, i) => (
        <li key={i}>{s}</li>
      ))}
    </ul>
  ) : (
    <p>Xana fərqi yoxdur.</p>
  );
}
