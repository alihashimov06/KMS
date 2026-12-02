import { Coauthors, useCoauthorNames } from "./Coauthors";
import { ResearchImport } from "./ResearchImport";
import { useState, type FormEvent } from "react";
import { Link, Route, Routes, useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  ChevronRight,
  Microscope,
  Pencil,
  Plus,
} from "lucide-react";
import { api, ApiError, errorText } from "./session";
import { ClearFiltersButton, Failure, Loading } from "./common";
import type { Page } from "./models";

const resource = "scientific-activities";
const root = "/" + resource;
const categories = {
  Book: "Kitab",
  TeachingAid: "Dərs vəsaiti",
  MethodicalInstruction: "Metodik göstəriş",
  Article: "Məqalə",
  Conference: "Konfrans",
  Project: "Layihə",
  Grant: "Qrant",
  MethodicalGuide: "Metodik vəsait",
};
interface Activity {
  id: string;
  teacherId: string;
  category: keyof typeof categories;
  title: string;
  activityDate: string;
  publisher: string | null;
  authors: AuthorName[];
  externalCoauthors: string[];
  description: string | null;
  version: number;
}
interface AuthorName {
  id: string;
  name: string;
  isSelf?: boolean;
}
function useAuthors() {
  return useQuery({
    queryKey: [resource, "authors"],
    queryFn: () => api<AuthorName[]>(resource + "/authors"),
  });
}
function CategoryOptions({
  includeProject = true,
}: {
  includeProject?: boolean;
}) {
  return Object.entries(categories)
    .filter(([key]) => includeProject || key !== "Project")
    .map(([value, name]) => (
      <option key={value} value={value}>
        {name}
      </option>
    ));
}
function Back() {
  return (
    <Link className="doc-back" to={root}>
      <ArrowLeft size={16} />
      Siyahıya qayıt
    </Link>
  );
}
const dateFormat = new Intl.DateTimeFormat("az", {
  dateStyle: "medium",
  timeZone: "UTC",
});
function List({ teacher }: { teacher: boolean }) {
  const suggestions = useCoauthorNames();
  const [page, setPage] = useState(1);
  const [category, setCategory] = useState("");
  const authors = useAuthors();
  const [filters, setFilters] = useState({
    teacherId: "",
    coauthorId: "",
    publishedOn: "",
    from: "",
    to: "",
  });
  function filter(key: keyof typeof filters, value: string) {
    setFilters({ ...filters, [key]: value });
    setPage(1);
  }
  const params = new URLSearchParams({ page: String(page), pageSize: "15" });
  for (const [key, value] of Object.entries({ ...filters, category }))
    if (value) {
      if (key === "coauthorId" && value.startsWith("name:")) params.set("coauthorName", value.slice(5));
      else params.set(key, value);
    }
  const invalid = !!(filters.from && filters.to && filters.from > filters.to);
  const query = useQuery({
    enabled: !invalid,
    queryKey: [resource, "list", params.toString()],
    queryFn: () => api<Page<Activity>>(resource + "?" + params),
  });
  return (
    <>
      <div className="doc-toolbar">
        <h2>{teacher ? "Mənim qeydlərim" : "Kafedranın qeydləri"}</h2>
        {teacher && (
          <div className="doc-controls"><Link className="doc-secondary" to={root + "/import"}>Fayldan idxal et</Link>
          <Link className="doc-action" to={root + "/new"}>
            <Plus size={16} />
            Yeni qeyd
          </Link></div>
        )}
      </div>
      <section className="panel">
        <div className="doc-field">
          <label htmlFor="research-filter">Kateqoriya üzrə filtr</label>
          <select
            id="research-filter"
            value={category}
            onChange={(e) => {
              setCategory(e.target.value);
              setPage(1);
            }}
          >
            <option value="">Bütün kateqoriyalar</option>
            <CategoryOptions />
          </select>
        </div>

          <div className="filter-grid">
            {(["teacherId", "coauthorId"] as const).map((key) => (
              <label className="doc-field" key={key}>
                {key === "teacherId" ? "Müəllif" : "Həmmüəllif"}
                <select aria-label={key==="teacherId"?"Müəllif":"Həmmüəllif"}
                  value={filters[key]}
                  onChange={(e) => filter(key, e.target.value)}
                >
                  <option value="">Hamısı</option>
                  {authors.data?.map((a) => (
                    <option key={a.id} value={a.id}>
                      {a.name}
                    </option>
                  ))}
                  {key === "coauthorId" && suggestions.data?.filter(n => !authors.data?.some(a => a.name === n)).map(n => <option key={n} value={"name:" + n}>{n}</option>)}
                </select>
              </label>
            ))}
            {(["publishedOn", "from", "to"] as const).map((key) => (
              <label className="doc-field" key={key}>
                {
                  {
                    publishedOn: "Çıxış tarixi",
                    from: "Tarixdən",
                    to: "Tarixədək",
                  }[key]
                }
                <input
                  type="date"
                  value={filters[key]}
                  onChange={(e) => filter(key, e.target.value)}
                />
              </label>
            ))}
            {authors.isError && (
              <Failure error={authors.error} retry={authors.refetch} />
            )}
            <ClearFiltersButton
              onClick={() => {
                setFilters({
                  teacherId: "",
                  coauthorId: "",
                  publishedOn: "",
                  from: "",
                  to: "",
                });
                setCategory("");
                setPage(1);
              }}
            />
          </div>
        {invalid ? (
          <p role="alert">Başlanğıc tarixi son tarixdən sonra ola bilməz.</p>
        ) : query.isError ? (
          <Failure error={query.error} retry={query.refetch} />
        ) : !query.data ? (
          <Loading />
        ) : (
          <>
            {query.data.items.length === 0 && (
              <p className="muted">Elmi fəaliyyət qeydi yoxdur.</p>
            )}
            {query.data.items.map((a) => (
              <Link key={a.id} className="doc-record" to={root + "/" + a.id}>
                <span className="doc-icon">
                  <Microscope size={18} />
                </span>
                <span className="doc-name">
                  <strong>{a.title}</strong>
                  <small>
                    {[...a.authors.map((n) => n.name), ...a.externalCoauthors].join(", ")} ·{" "}
                    {categories[a.category]} ·{" "}
                    {dateFormat.format(new Date(a.activityDate))}
                  </small>
                </span>
                <ChevronRight size={16} />
              </Link>
            ))}
            {(page > 1 || query.data.total > 15) && (
              <div className="pager">
                <button disabled={page === 1} onClick={() => setPage(page - 1)}>
                  Əvvəlki
                </button>
                {page}
                <button
                  disabled={page * 15 >= query.data.total}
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
function Editor({ initial }: { initial?: Activity }) {
  const [record] = useState(initial);
  const [selected, setSelected] = useState({ coauthorIds: initial?.authors.filter(a => a.id !== initial.teacherId).map(a => a.id) ?? [], externalCoauthors: initial?.externalCoauthors ?? [] });
  const authors = useAuthors();
  const client = useQueryClient(),
    navigate = useNavigate();
  const save = useMutation({
    mutationFn: async (values: object) => {
      if (record) {
        await api(resource + "/" + record.id, "PUT", {
          ...values,
          version: record.version,
        });
        return record.id;
      }
      return (await api<{ id: string }>(resource, "POST", values)).id;
    },
    onError: async (error) => {
      if (record && error instanceof ApiError && error.status === 409) {
        await client.invalidateQueries({
          queryKey: [resource, "detail", record.id],
        });
      }
    },
    onSuccess: async (id) => {
      await Promise.all(
        [[resource], ["dashboard"]].map((queryKey) =>
          client.invalidateQueries({ queryKey }),
        ),
      );
      navigate(root + "/" + id, { replace: true });
    },
  });
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const values = new FormData(e.currentTarget);
    const fields = Object.fromEntries(
      Array.from(values, ([k, v]) => [k, String(v).trim() || null]),
    );
    save.mutate({
      ...fields,
      ...selected,
    });
  }
  const status = save.error instanceof ApiError ? save.error.status : 0;
  return (
    <>
      <Back />
      <form className="panel doc-form" onSubmit={submit}>
        <h2>{record ? "Qeydə düzəliş" : "Yeni elmi fəaliyyət"}</h2>
        <div className="doc-field">
          <label htmlFor="research-category">Kateqoriya</label>
          <select
            id="research-category"
            name="category"
            defaultValue={record?.category ?? "Article"}
            required
          >
            <CategoryOptions includeProject={record?.category === "Project"} />
          </select>
        </div>
        <label className="doc-field">
          Başlıq
          <input
            required
            maxLength={300}
            name="title"
            defaultValue={record?.title}
          />
        </label>
        <label className="doc-field">
          Çıxış tarixi
          <input
            required
            type="date"
            name="activityDate"
            defaultValue={record?.activityDate}
          />
        </label>
        <label className="doc-field">
          Nəşriyyat (istəyə bağlı)
          <input
            name="publisher"
            maxLength={300}
            defaultValue={record?.publisher ?? ""}
          />
        </label>
        {authors.isError ? <Failure error={authors.error} retry={authors.refetch} /> : !authors.data ? <Loading /> :
          <Coauthors authors={authors.data} value={selected} change={setSelected} />}
        <label className="doc-field">
          Təsvir (istəyə bağlı)
          <textarea
            name="description"
            maxLength={4000}
            defaultValue={record?.description ?? ""}
          />
        </label>
        {save.isError && (
          <div role="alert">
            {status === 409
              ? "Qeyd dəyişib. Düzəlişləri müqayisə etmək üçün son versiyanı açın."
              : status === 404
                ? "Qeyd və ya hesabınıza bağlı müəllim profili tapılmadı."
                : status === 400
                  ? "Başlığı, tarixi və kateqoriyanı yoxlayın."
                  : errorText(save.error)}
            {status === 409 && record && (
              <Link className="doc-secondary" to={root + "/" + record.id}>
                Son versiyanı aç
              </Link>
            )}
          </div>
        )}
        <button
          className="doc-action"
          disabled={!authors.data || save.isPending || status === 409}
        >
          {record ? "Dəyişiklikləri saxla" : "Qeydi yarat"}
        </button>
      </form>
    </>
  );
}
function RecordView({
  teacher,
  edit = false,
}: {
  teacher: boolean;
  edit?: boolean;
}) {
  const { id } = useParams();
  const query = useQuery({
    queryKey: [resource, "detail", id],
    queryFn: () => api<Activity>(resource + "/" + id),
  });
  if (query.isError)
    return (
      <>
        <Back />
        {query.error instanceof ApiError && query.error.status === 404 ? (
          <p role="alert">Qeyd tapılmadı və ya ona girişiniz yoxdur.</p>
        ) : (
          <Failure error={query.error} retry={query.refetch} />
        )}
      </>
    );
  if (!query.data) return <Loading />;
  const a = query.data;
  if (edit) return <Editor key={id} initial={a} />;
  return (
    <>
      <Back />
      <article className="panel doc-detail">
        <div className="doc-heading">
          <div>
            <small>{categories[a.category]}</small>
            <h2>{a.title}</h2>
          </div>
          {teacher && (
            <Link className="doc-secondary" to={root + "/" + a.id + "/edit"}>
              <Pencil size={16} />
              Düzəliş et
            </Link>
          )}
        </div>
        <div className="data-row">
          <span>Müəlliflər ({a.authors.length + a.externalCoauthors.length})</span>
          <strong>{[...a.authors.map((n) => n.name), ...a.externalCoauthors].join(", ")}</strong>
        </div>
        <div className="data-row">
          <span>Çıxış tarixi</span>
          <time dateTime={a.activityDate}>
            {dateFormat.format(new Date(a.activityDate))}
          </time>
        </div>
        {a.publisher && (
          <div className="data-row">
            <span>Nəşriyyat</span>
            <strong>{a.publisher}</strong>
          </div>
        )}
        {a.description && (
          <p className="whitespace-pre-wrap break-words">{a.description}</p>
        )}
      </article>
    </>
  );
}
export function Research({ teacher }: { teacher: boolean }) {
  const forbidden = (
    <p role="alert">Elmi fəaliyyət qeydlərini yalnız müəllim dəyişə bilər.</p>
  );
  return (
    <Routes>
      <Route index element={<List teacher={teacher} />} />
      <Route path="import" element={teacher ? <ResearchImport categories={categories} /> : forbidden} />
      <Route path="new" element={teacher ? <Editor /> : forbidden} />
      <Route
        path=":id/edit"
        element={teacher ? <RecordView teacher edit /> : forbidden}
      />
      <Route path=":id" element={<RecordView teacher={teacher} />} />
    </Routes>
  );
}
