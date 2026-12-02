import { useRef, useState, type ComponentProps, type FormEvent } from "react";
import { Plus, Save, Send, Trash2, type LucideIcon } from "lucide-react";
import { Link, Route, Routes, useParams, useNavigate } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError, errorText } from "./session";
import { Failure, Loading } from "./common";
import { loadPages } from "./loadPages";
import type { Page } from "./models";

const resource = "work-plans";
const root = "/" + resource;
const statuses = {
  Draft: "Qaralama",
  Submitted: "Təsdiq gözləyir",
  ReturnedForRevision: "Düzəlişə qaytarılıb",
  Approved: "Təsdiqlənib",
};
const categories = {
  Teaching: "Tədris",
  Scientific: "Elmi",
  Methodical: "Metodik",
  Other: "Digər",
};
type Status = keyof typeof statuses;
interface Year {
  id: string;
  name: string;
  isReadOnly: boolean;
}
interface Plan {
  id: string;
  academicYearId: string;
  teacherId: string;
  status: Status;
  version: number;
}
interface Activity {
  category: keyof typeof categories;
  description: string;
  plannedResult: string;
  actualResult: string | null;
}
interface Details {
  plan: Plan;
  activities: Activity[];
  history: {
    version: number;
    status: Status;
    at: string;
    comment: string | null;
  }[];
}
function TeacherName({ id }: { id: string }) {
  const q = useQuery({
    queryKey: ["teacher-profile", id],
    queryFn: () =>
      api<{ firstName: string; lastName: string; email: string }>(
        "teachers/" + id,
      ),
  });
  if (q.isError) return <span>Müəllim məlumatı yüklənmədi</span>;
  return (
    <span>
      {q.data
        ? [q.data.firstName, q.data.lastName].join(" ").trim() || q.data.email
        : "Yüklənir…"}
    </span>
  );
}
function List({ head, years }: { head: boolean; years: Year[] }) {
  const [page, setPage] = useState(1),
    [year, setYear] = useState("");
  const [teacherId, setTeacherId] = useState("");
  const teachers = useQuery({
    enabled: head,
    queryKey: ["plan-teachers"],
    queryFn: () => loadPages<{id: string; firstName: string; lastName: string; email: string}>("teachers"),
  });
  const client = useQueryClient(),
    navigate = useNavigate();
  const q = useQuery({
    queryKey: [resource, "list", page],
    queryFn: () => api<Page<Plan>>(resource + "?pageSize=15&page=" + page),
  });
  const create = useMutation({
    mutationFn: () =>
      api<{ id: string }>(resource, "POST", { academicYearId: year, ...(head ? { teacherId } : {}) }),
    onSuccess: async ({ id }) => {
      await client.invalidateQueries({ queryKey: [resource, "list"] });
      navigate(root + "/" + id);
    },
  });
  const existing = q.data?.items.find(plan =>
    plan.academicYearId === year && (!head || plan.teacherId === teacherId));
  return (
    <>
        <form
          className="panel doc-form"
          onSubmit={(e) => {
            e.preventDefault();
            create.mutate();
          }}
        >
          <h2>Yeni fərdi iş planı</h2>
          {head && <div className="doc-field">
            <label htmlFor="plan-teacher">Müəllim</label>
            <select id="plan-teacher" required value={teacherId} onChange={e => { setTeacherId(e.target.value); create.reset(); }}>
              <option value="">Müəllimi seçin</option>
              {teachers.data?.map(t => <option key={t.id} value={t.id}>{[t.firstName,t.lastName].join(" ").trim() || t.email}</option>)}
            </select>
          </div>}
          {head && teachers.isError && <Failure error={teachers.error} retry={teachers.refetch} />}
          <label className="doc-field">
            Tədris ili
            <select
              required
              value={year}
              onChange={(e) => {
                setYear(e.target.value);
                create.reset();
              }}
            >
              <option value="">Tədris ilini seçin</option>
              {years
                .filter((y) => !y.isReadOnly)
                .map((y) => (
                  <option key={y.id} value={y.id}>
                    {y.name}
                  </option>
                ))}
            </select>
          </label>
          {!years.some(y => !y.isReadOnly) && <p>Plan yaratmaq üçün açıq tədris ili lazımdır.</p>}
          {existing ? <Link className="doc-action" to={root + "/" + existing.id}>Bu ilin planını aç</Link> :
          <button className="doc-action" disabled={!year || (head && !teacherId) || create.isPending}>
            Plan yarat
          </button>}
          {create.isError && (
            <p role="alert">
              {create.error instanceof ApiError && create.error.status === 409
                ? "Bu il üçün plan artıq mövcuddur və ya tədris ili bağlanıb. Mövcud planı aşağıdakı siyahıdan açın."
                : errorText(create.error)}
            </p>
          )}
        </form>
      <section className="panel">
        <h2>{head ? "Kafedranın planları" : "Mənim planlarım"}</h2>
        {q.isError ? (
          <Failure error={q.error} retry={q.refetch} />
        ) : !q.data ? (
          <Loading />
        ) : (
          <>
            {!q.data.items.length && <p>Plan yoxdur.</p>}
            {q.data.items.map((p) => (
              <Link className="doc-record" key={p.id} to={root + "/" + p.id}>
                <span className="doc-name">
                  <strong>
                    {years.find((y) => y.id === p.academicYearId)?.name}
                  </strong>
                  {head && <TeacherName id={p.teacherId} />}
                </span>
                <span className="doc-status">{statuses[p.status]}</span>
              </Link>
            ))}
            {(page > 1 || q.data.total > 15) && (
              <div className="pager">
                <button disabled={page === 1} onClick={() => setPage(page - 1)}>
                  Əvvəlki
                </button>
                {page}
                <button
                  disabled={page * 15 >= q.data.total}
                  onClick={() => setPage(page + 1)}
                >
                  Növbəti
                </button>
              </div>
            )}
          </>
        )}
      </section>
    </>
  );
}
function PlanAction({ label, compactLabel, icon: Icon, type = "button", ...props }: ComponentProps<"button"> & {
  label: string;
  compactLabel: string;
  icon: LucideIcon;
}) {
  return (
    <button type={type} aria-label={label} {...props}>
      <Icon size={16} aria-hidden="true" />
      <span className="plan-action-label">{label}</span>
      <span className="plan-action-short">{compactLabel}</span>
    </button>
  );
}

function PlanBody({
  data,
  year,
  head,
}: {
  data: Details;
  year?: Year;
  head: boolean;
}) {
  const { plan, activities, history } = data;
  const client = useQueryClient();
  const [draft, setDraft] = useState(
    activities.map((a, i) => ({ ...a, key: i })),
  );
  const [comment, setComment] = useState("");
  const [confirmDelete, setConfirmDelete] = useState(false);
  const deleteButton = useRef<HTMLButtonElement>(null);
  const navigate = useNavigate();
  const path = resource + "/" + plan.id;
  const change = useMutation({
    mutationFn: (action: "save" | "submit" | "approve" | "return" | "reopen" | "delete") => {
      const version = plan.version;
      if (action === "delete") return api(path + "?version=" + version, "DELETE");
      if (action === "save")
        return api(path, "PUT", {
          version,
          activities: draft.map(
            ({ category, description, plannedResult, actualResult }) => ({
              category,
              description: description.trim(),
              plannedResult: plannedResult.trim(),
              actualResult: actualResult?.trim() || null,
            }),
          ),
        });
      return api(
        path + "/" + action,
        "POST",
        action === "return"
          ? { version, comment: comment.trim() }
          : { version },
      );
    },
    onSuccess: async (_, action) => {
      if (action === "delete") {
        navigate(root, { replace: true });
        await client.invalidateQueries({ queryKey: [resource, "list"] });
      } else await client.invalidateQueries({ queryKey: [resource] });
    },
  });
  const editable =
    !!year &&
    !year.isReadOnly &&
    (plan.status === "Draft" || plan.status === "ReturnedForRevision");
  const review =
    !!year && !year.isReadOnly && head && plan.status === "Submitted";
  const dirty =
    JSON.stringify(draft.map(({ key, ...fields }) => fields)) !==
    JSON.stringify(activities);
  const conflict =
    change.error instanceof ApiError && change.error.status === 409;
  function save(e: FormEvent) {
    e.preventDefault();
    change.mutate("save");
  }
  function field(index: number, values: Partial<Activity>) {
    setDraft(draft.map((a, i) => (i === index ? { ...a, ...values } : a)));
  }
  return (
    <>
      <section className="panel doc-form">
        <h2>{year?.name} üzrə fərdi iş planı</h2>
        {head && <TeacherName id={plan.teacherId} />}
        <strong className="doc-status">{statuses[plan.status]}</strong>
        {year?.isReadOnly && <p>Tədris ili yalnız oxumaq üçün açıqdır.</p>}
        {editable ? (
          <form className="doc-form" onSubmit={save}>
            <h3>Fəaliyyətlər</h3>
            {draft.map((a, i) => (
              <fieldset className="doc-form" key={a.key}>
                <legend>Fəaliyyət {i + 1}</legend>
                <label className="doc-field">
                  Kateqoriya
                  <select
                    value={a.category}
                    onChange={(e) =>
                      field(i, {
                        category: e.target.value as Activity["category"],
                      })
                    }
                  >
                    {Object.entries(categories).map(([v, l]) => (
                      <option key={v} value={v}>
                        {l}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="doc-field">
                  Təsvir
                  <textarea
                    required
                    maxLength={2000}
                    value={a.description}
                    onChange={(e) => field(i, { description: e.target.value })}
                  />
                </label>
                <label className="doc-field">
                  Planlaşdırılan nəticə
                  <textarea
                    required
                    maxLength={2000}
                    value={a.plannedResult}
                    onChange={(e) =>
                      field(i, { plannedResult: e.target.value })
                    }
                  />
                </label>
                <label className="doc-field">
                  Faktiki nəticə (istəyə bağlı)
                  <textarea
                    maxLength={2000}
                    value={a.actualResult ?? ""}
                    onChange={(e) =>
                      field(i, { actualResult: e.target.value || null })
                    }
                  />
                </label>
                <button
                  type="button"
                  className="doc-secondary doc-danger"
                  onClick={() =>
                    setDraft(draft.filter((item) => item.key !== a.key))
                  }
                >
                  <Trash2 size={16} aria-hidden="true" /> Fəaliyyəti sil
                </button>
              </fieldset>
            ))}
            <div className="plan-actions" role="group" aria-label="Plan əməliyyatları">
              <PlanAction
                icon={Plus} label="Fəaliyyət əlavə et" compactLabel="Əlavə et" className="doc-secondary"
                onClick={() => setDraft([
                  ...draft,
                  { key: (draft.at(-1)?.key ?? -1) + 1, category: "Teaching", description: "", plannedResult: "", actualResult: null },
                ])}
              />
              <PlanAction
                icon={Save} label="Dəyişiklikləri saxla" compactLabel="Saxla" className="doc-action" type="submit"
                disabled={!dirty || change.isPending || conflict || draft.some(a => !a.description.trim() || !a.plannedResult.trim())}
              />
              {!head && (
                <PlanAction
                  icon={Send} label="Müdirə göndər" compactLabel="Göndər" className="doc-secondary"
                  disabled={dirty || !activities.length || change.isPending || conflict}
                  onClick={() => change.mutate("submit")}
                />
              )}
              <PlanAction
                ref={deleteButton} icon={Trash2} label="Planı sil" compactLabel="Sil" className="doc-secondary doc-danger"
                disabled={change.isPending || conflict} aria-expanded={confirmDelete}
                aria-controls={confirmDelete ? "plan-delete-confirmation" : undefined}
                onClick={() => setConfirmDelete(!confirmDelete)}
              />
            </div>
            {confirmDelete && (
              <div id="plan-delete-confirmation" className="doc-controls" role="group" aria-labelledby="plan-delete-question">
                <p id="plan-delete-question">Plan, fəaliyyətləri və tarixçəsi silinsin?</p>
                <button type="button" className="doc-action doc-danger" disabled={change.isPending || conflict} onClick={() => change.mutate("delete")}>
                  <Trash2 size={16} aria-hidden="true" /> Bəli, planı sil
                </button>
                <button type="button" className="doc-secondary" disabled={change.isPending} onClick={() => {
                  setConfirmDelete(false);
                  deleteButton.current?.focus();
                }}>Ləğv et</button>
              </div>
            )}
          </form>
        ) : (
          <>
            <h3>Fəaliyyətlər</h3>
            {activities.map((a, i) => (
              <article key={i}>
                <strong>{categories[a.category]}</strong>
                <p>{a.description}</p>
                <p>Planlaşdırılan nəticə — {a.plannedResult}</p>
                {a.actualResult && <p>Faktiki nəticə — {a.actualResult}</p>}
              </article>
            ))}
          </>
        )}
        {year && !year.isReadOnly && !editable && <div>
          <button type="button" className="doc-secondary" disabled={change.isPending || conflict} onClick={() => change.mutate("reopen")}>Qaralamaya qaytar</button>
          <p className="muted">Dəyişiklik və ya silmək üçün planı qaralamaya qaytarın. Dəyişdirilmiş plan yenidən təsdiqə göndərilir.</p>
        </div>}
        {review && (
          <div className="doc-form">
            <button
              className="doc-action"
              disabled={change.isPending || conflict}
              onClick={() => change.mutate("approve")}
            >
              Təsdiqlə
            </button>
            <label className="doc-field">
              Qaytarma səbəbi
              <textarea
                maxLength={2000}
                value={comment}
                onChange={(e) => setComment(e.target.value)}
              />
            </label>
            <button
              className="doc-secondary"
              disabled={!comment.trim() || change.isPending || conflict}
              onClick={() => change.mutate("return")}
            >
              Düzəlişə qaytar
            </button>
          </div>
        )}
        {change.isError && (
          <p role="alert">
            {conflict ? (
              <>
                Plan dəyişib və ya tədris ili bağlanıb.{" "}
                <button className="doc-secondary" onClick={() => window.location.reload()}>
                  Son versiyanı aç
                </button>
              </>
            ) : (
              errorText(change.error)
            )}
          </p>
        )}
      </section>
      <section className="panel">
        <h2>Planın tarixçəsi</h2>
        {history.map((h) => (
          <div className="data-row" key={h.version}>
            <span>
              {statuses[h.status]} · {new Date(h.at).toLocaleString("az")}
            </span>
            {h.comment && <strong>{h.comment}</strong>}
          </div>
        ))}
      </section>
    </>
  );
}
function Detail({ head, years }: { head: boolean; years: Year[] }) {
  const { id } = useParams();
  const q = useQuery({
    queryKey: [resource, "detail", id],
    queryFn: () => api<Details>(resource + "/" + id),
    refetchOnWindowFocus: false,
  });
  return (
    <>
      <Link className="doc-back" to={root}>
        Siyahıya qayıt
      </Link>
      {q.isError ? (
        q.error instanceof ApiError && q.error.status === 404 ? (
          <p role="alert">Plan tapılmadı və ya giriş icazəniz yoxdur.</p>
        ) : (
          <Failure error={q.error} retry={q.refetch} />
        )
      ) : !q.data ? (
        <Loading />
      ) : (
        <PlanBody
          key={id + "-" + q.data.plan.version}
          data={q.data}
          head={head}
          year={years.find((y) => y.id === q.data.plan.academicYearId)}
        />
      )}
    </>
  );
}
export function WorkPlans({ head }: { head: boolean }) {
  const q = useQuery({ queryKey: ["plan-years"], queryFn: () => loadPages<Year>("academic-years") });
  if (q.isError) return <Failure error={q.error} retry={q.refetch} />;
  if (!q.data) return <Loading />;
  return (
    <Routes>
      <Route index element={<List head={head} years={q.data} />} />
      <Route path=":id" element={<Detail head={head} years={q.data} />} />
    </Routes>
  );
}
