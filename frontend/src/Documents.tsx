import { useState, type FormEvent } from "react";
import {
  Link,
  Navigate,
  NavLink,
  Route,
  Routes,
  useNavigate,
  useParams,
} from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Archive,
  ArrowLeft,
  ChevronRight,
  Download,
  FileText,
  History,
  Plus,
  Upload,
} from "lucide-react";
import { api, ApiError, errorText } from "./session";
import { downloadFile } from "./download";
import { Failure, Loading } from "./common";
import { Page } from "./models";
import "./documents.css";

const statuses = {
  Draft: "Qaralama",
  Submitted: "Yoxlamada",
  ReturnedForRevision: "Düzəlişə qaytarılıb",
  Approved: "Təsdiqlənib",
  Archived: "Arxivdə",
};
type Status = keyof typeof statuses;
interface Summary {
  id: string;
  title: string;
  category: string;
  status: Status;
  currentVersion: number;
}
interface Version {
  number: number;
  fileName: string;
  size: number;
  uploadedAt: string;
}
interface Details {
  document: Summary;
  versions: Version[];
  reviewHistory: {
    version: number;
    status: Status;
    at: string;
    comment: string | null;
  }[];
}
const date = new Intl.DateTimeFormat("az", {
  dateStyle: "short",
  timeStyle: "short",
  timeZone: "Asia/Baku",
});
function StatusLabel({ status }: { status: Status }) {
  return <span className={"doc-status " + status}>{statuses[status]}</span>;
}
function documentError(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 409)
      return "Sənəd dəyişib. Cari versiyanı və statusu yenidən yoxlayın.";
    if (error.status === 413)
      return "Fayl serverdə təyin edilmiş ölçü həddini aşır.";
    if (error.status === 400)
      return "Məlumatlar qəbul edilmədi. Formanı və PDF faylını yoxlayın.";
    if (error.status === 404)
      return "Sənəd tapılmadı və ya ona girişiniz yoxdur.";
  }
  return errorText(error);
}
function Back({ archive = false }: { archive?: boolean }) {
  return (
    <Link
      className="doc-back"
      to={archive ? "/documents/archive" : "/documents"}
    >
      <ArrowLeft size={16} />
      {archive ? "Arxivə qayıt" : "Reyestrə qayıt"}
    </Link>
  );
}
function Registry({
  archive,
  secretary,
}: {
  archive: boolean;
  secretary: boolean;
}) {
  const [page, setPage] = useState(1);
  const rows = useQuery({
    queryKey: ["documents", "list", archive, page],
    queryFn: () =>
      api<Page<Summary>>(
        `documents${archive ? "/archive" : ""}?page=${page}&pageSize=15`,
      ),
  });
  return (
    <>
      <div className="doc-toolbar">
        <nav aria-label="Sənəd siyahıları" className="doc-tabs">
          <NavLink end to="/documents">
            <FileText size={16} />
            Reyestr
          </NavLink>
          <NavLink to="/documents/archive">
            <Archive size={16} />
            Arxiv
          </NavLink>
        </nav>
        {secretary && !archive && (
          <Link className="doc-action" to="/documents/new">
            <Plus size={16} />
            Yeni sənəd
          </Link>
        )}
      </div>
      <section className="panel">
        <h2>{archive ? "Arxivləşdirilmiş sənədlər" : "Aktiv sənədlər"}</h2>
        {rows.isError ? (
          <Failure error={rows.error} retry={rows.refetch} />
        ) : !rows.data ? (
          <Loading />
        ) : (
          <>
            {rows.data.items.length === 0 && (
              <p className="muted">Bu siyahıda sənəd yoxdur.</p>
            )}
            {rows.data.items.map((doc) => (
              <Link
                className="doc-record"
                key={doc.id}
                to={"/documents/" + doc.id}
              >
                <span className="doc-icon">
                  <FileText size={20} />
                </span>
                <span className="doc-name">
                  <strong>{doc.title}</strong>
                  <small>
                    {doc.category} · Versiya {doc.currentVersion}
                  </small>
                </span>
                <StatusLabel status={doc.status} />
                <ChevronRight size={16} />
              </Link>
            ))}
            {(page > 1 || rows.data.total > 15) && (
              <div className="pager">
                <button disabled={page === 1} onClick={() => setPage(page - 1)}>
                  Əvvəlki
                </button>
                {page}
                <button
                  disabled={page * 15 >= rows.data.total}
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
function FileField() {
  return (
    <label className="doc-field">
      PDF faylı
      <input name="file" type="file" accept=".pdf,application/pdf" required />
    </label>
  );
}
function NewDocument() {
  const navigate = useNavigate();
  const client = useQueryClient();
  const create = useMutation({
    mutationFn: (form: FormData) =>
      api<{ id: string }>("documents", "POST", form),
    onSuccess: async (result) => {
      await client.invalidateQueries({ queryKey: ["documents", "list"] });
      navigate("/documents/" + result.id, { replace: true });
    },
  });
  return (
    <>
      <Back />
      <form
        className="panel doc-form"
        onSubmit={(event) => {
          event.preventDefault();
          create.mutate(new FormData(event.currentTarget));
        }}
      >
        <h2>Yeni sənəd</h2>
        <label className="doc-field">
          Sənədin başlığı
          <input name="title" maxLength={200} required />
        </label>
        <label className="doc-field">
          Kateqoriya
          <input name="category" maxLength={80} required />
        </label>
        <FileField />
        {create.isError && <p role="alert">{documentError(create.error)}</p>}
        <button className="doc-action" disabled={create.isPending}>
          <Upload size={16} />
          Qaralama kimi yüklə
        </button>
      </form>
    </>
  );
}
function DocumentDetail({ id, roles }: { id: string; roles: string[] }) {
  const path = "documents/" + id;
  const client = useQueryClient();
  const details = useQuery({
    queryKey: ["documents", id],
    queryFn: () => api<Details>(path),
  });
  const [returning, setReturning] = useState(false);
  const [comment, setComment] = useState("");
  const [fileKey, setFileKey] = useState(0);
  const refresh = async () => {
    await Promise.all(
      [["documents"], ["dashboard"], ["inbox"]].map((queryKey) =>
        client.invalidateQueries({ queryKey }),
      ),
    );
  };
  const change = useMutation({
    mutationFn: ({ action, body }: { action: string; body: object }) =>
      api(path + "/" + action, "POST", body),
    onSuccess: async () => {
      setReturning(false);
      setComment("");
      setFileKey((n) => n + 1);
      await refresh();
    },
    onError: async (error) => {
      if (error instanceof ApiError && error.status === 409) await refresh();
    },
  });
  const download = useMutation({
    mutationFn: (v: Version) =>
      downloadFile(path + "/versions/" + v.number + "/file", v.fileName),
  });
  if (details.isError)
    return (
      <>
        <Back />
        <p role="alert">{documentError(details.error)}</p>
        <button className="doc-secondary" onClick={() => details.refetch()}>
          Yenidən cəhd et
        </button>
      </>
    );
  if (!details.data) return <Loading />;
  const { document: doc, versions, reviewHistory } = details.data;
  const secretary = roles.includes("DepartmentSecretary"),
    head = roles.includes("DepartmentHead");
  const expectedVersion = doc.currentVersion;
  function review(action: string) {
    change.mutate({
      action,
      body:
        action === "return"
          ? { expectedVersion, comment: comment.trim() }
          : { expectedVersion },
    });
  }
  function append(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const body = new FormData(event.currentTarget);
    body.set("expectedVersion", String(expectedVersion));
    change.mutate({ action: "versions", body });
  }
  return (
    <>
      <Back archive={doc.status === "Archived"} />
      <article className="panel doc-detail">
        <div className="doc-heading">
          <div>
            <small>
              {doc.category} · Versiya {doc.currentVersion}
            </small>
            <h2>{doc.title}</h2>
          </div>
          <StatusLabel status={doc.status} />
        </div>
        {secretary && doc.status === "Draft" && (
          <button
            className="doc-action"
            disabled={change.isPending}
            onClick={() => review("submit")}
          >
            Yoxlamaya göndər
          </button>
        )}
        {head && doc.status === "Submitted" && (
          <div className="doc-controls">
            <button
              className="doc-action"
              disabled={change.isPending}
              onClick={() => review("approve")}
            >
              Təsdiqlə
            </button>
            <button
              className="doc-secondary"
              disabled={change.isPending}
              onClick={() => setReturning(!returning)}
            >
              {returning ? "İmtina et" : "Düzəlişə qaytar"}
            </button>
          </div>
        )}
        {head && doc.status === "Submitted" && returning && (
          <form
            className="doc-form"
            onSubmit={(e) => {
              e.preventDefault();
              review("return");
            }}
          >
            <label className="doc-field">
              Qaytarma səbəbi
              <textarea
                required
                maxLength={2000}
                value={comment}
                onChange={(e) => setComment(e.target.value)}
              />
            </label>
            <button
              className="doc-action"
              disabled={!comment.trim() || change.isPending}
            >
              Səbəblə qaytar
            </button>
          </form>
        )}
        {head && doc.status === "Approved" && (
          <button
            className="doc-action"
            disabled={change.isPending}
            onClick={() => review("archive")}
          >
            <Archive size={16} />
            Arxivləşdir
          </button>
        )}
        {secretary &&
          (doc.status === "Draft" || doc.status === "ReturnedForRevision") && (
            <form
              key={fileKey}
              className="doc-form doc-revision"
              onSubmit={append}
            >
              <h3>Yeni versiya</h3>
              <FileField />
              <button className="doc-secondary" disabled={change.isPending}>
                <Upload size={16} />
                Versiyanı yüklə
              </button>
            </form>
          )}
        {change.isError && <p role="alert">{documentError(change.error)}</p>}
      </article>
      <article className="panel">
        <h3>
          <FileText />
          Fayl versiyaları
        </h3>
        {versions
          .slice()
          .reverse()
          .map((v) => (
            <div className="doc-record" key={v.number}>
              <div className="doc-name">
                <strong>{v.fileName}</strong>
                <small>
                  Versiya {v.number} · {date.format(new Date(v.uploadedAt))}
                </small>
              </div>
              <button
                className="doc-secondary"
                disabled={download.isPending}
                aria-label={`Versiya ${v.number} endir`}
                onClick={() => download.mutate(v)}
              >
                <Download size={15} />
                Endir
              </button>
            </div>
          ))}
        {download.isError && (
          <p role="alert">{documentError(download.error)}</p>
        )}
      </article>
      <article className="panel">
        <h3>
          <History />
          Qərar tarixçəsi
        </h3>
        {!reviewHistory.length && <p className="muted">Hələ qərar yoxdur.</p>}
        {reviewHistory
          .slice()
          .reverse()
          .map((e, i) => (
            <div className="doc-event" key={i}>
              <strong>{statuses[e.status]}</strong>
              <small>
                Versiya {e.version} · {date.format(new Date(e.at))}
              </small>
              {e.comment && <p>{e.comment}</p>}
            </div>
          ))}
      </article>
    </>
  );
}
function DetailRoute({ roles }: { roles: string[] }) {
  const { id } = useParams();
  return <DocumentDetail key={id} id={id!} roles={roles} />;
}
export function Documents({ roles }: { roles: string[] }) {
  const secretary = roles.includes("DepartmentSecretary");
  return (
    <Routes>
      <Route
        index
        element={
          <Registry key="active" archive={false} secretary={secretary} />
        }
      />
      <Route
        path="archive"
        element={<Registry key="archive" archive secretary={secretary} />}
      />
      <Route
        path="new"
        element={
          secretary ? <NewDocument /> : <Navigate to="/documents" replace />
        }
      />
      <Route path=":id" element={<DetailRoute roles={roles} />} />
    </Routes>
  );
}
