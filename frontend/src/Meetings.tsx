import { useState, type FormEvent } from "react";
import { Link, Route, Routes, useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError, errorText } from "./session";
import { Failure, Loading } from "./common";
import { useDepartments } from "./useDepartments";
import type { Page, Profile } from "./models";

const root = "/meetings";
const labels = {
  agenda: "Gündəlik",
  participants: "İştirakçılar",
  minutes: "Protokol",
  decisions: "Qərarlar",
};
const attendance = {
  Invited: "Dəvət edilib",
  Present: "İştirak edib",
  Absent: "İştirak etməyib",
};
type Section = keyof typeof labels;
type Person = { accountId: string; attendance: keyof typeof attendance };
type Account = { id: string; email: string };
interface Meeting {
  id: string;
  title: string;
  startsAt: string;
  departmentId: string;
  version: number;
}
interface Detail {
  meeting: Meeting;
  agenda: string[];
  participants: Person[];
  minutes: string | null;
  decisions: { id: string; text: string }[];
}
const date = new Intl.DateTimeFormat("az", {
  dateStyle: "medium",
  timeStyle: "short",
});
function Back() {
  return (
    <Link className="doc-back" to={root}>
      İclas siyahısına qayıt
    </Link>
  );
}
function List({ editor }: { editor: boolean }) {
  const [page, setPage] = useState(1);
  const q = useQuery({
    queryKey: ["meetings", "list", page],
    queryFn: () => api<Page<Meeting>>("meetings?pageSize=20&page=" + page),
  });
  return (
    <>
      <div className="doc-toolbar">
        <h2>{editor ? "Kafedranın iclasları" : "İştirak etdiyim iclaslar"}</h2>
        {editor && (
          <Link to={root + "/new"} className="doc-action">
            Yeni iclas
          </Link>
        )}
      </div>
      <section className="panel">
        {q.isError ? (
          <Failure error={q.error} retry={q.refetch} />
        ) : !q.data ? (
          <Loading />
        ) : (
          <>
            {q.data.items.length === 0 && <p>İclas yoxdur.</p>}
            {q.data.items.map((m) => (
              <Link className="doc-record" to={root + "/" + m.id} key={m.id}>
                <span className="doc-name">
                  <strong>{m.title}</strong>
                  <time dateTime={m.startsAt}>
                    {date.format(new Date(m.startsAt))}
                  </time>
                </span>
              </Link>
            ))}
            {(page > 1 || q.data.total > 20) && (
              <div className="pager">
                <button disabled={page === 1} onClick={() => setPage(page - 1)}>
                  Əvvəlki
                </button>
                {page}
                <button
                  disabled={page * 20 >= q.data.total}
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
function Create() {
  const deps = useDepartments(),
    client = useQueryClient(),
    navigate = useNavigate();
  const department = deps.data?.items[0];
  const create = useMutation({
    mutationFn: (input: { title: string; startsAt: string }) =>
      api<{ id: string }>("meetings", "POST", {
        ...input,
        departmentId: department!.id,
      }),
    onSuccess: async ({ id }) => {
      await client.invalidateQueries({ queryKey: ["meetings", "list"] });
      navigate(root + "/" + id, { replace: true });
    },
  });
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const title = String(f.get("title")).trim();
    if (title && department)
      create.mutate({
        title,
        startsAt: new Date(String(f.get("startsAt"))).toISOString(),
      });
  }
  return (
    <>
      <Back />
      {deps.isError ? (
        <Failure error={deps.error} retry={deps.refetch} />
      ) : !deps.data ? (
        <Loading />
      ) : !department ? (
        <p role="alert">Kafedra tapılmadı.</p>
      ) : (
        <form className="panel doc-form" onSubmit={submit}>
          <h2>Yeni iclas</h2>
          <p>{department.name}</p>
          <label className="doc-field">
            İclasın adı
            <input name="title" required maxLength={200} pattern={".*\\S.*"} />
          </label>
          <label className="doc-field">
            Başlama vaxtı
            <input type="datetime-local" name="startsAt" required />
          </label>
          <button className="doc-action" disabled={create.isPending}>
            İclas yarat
          </button>
          {create.isError && <p role="alert">{errorText(create.error)}</p>}
        </form>
      )}
    </>
  );
}
interface Edit {
  section: Section;
  decisionId?: string;
}
function Editor({
  initial,
  edit,
  accounts,
  close,
}: {
  initial: Detail;
  edit: Edit;
  accounts: Account[];
  close: () => void;
}) {
  const [base] = useState(initial),
    [people, setPeople] = useState(base.participants);
  const [text, setText] = useState(
    edit.section === "agenda"
      ? base.agenda.join("\n")
      : edit.section === "minutes"
        ? (base.minutes ?? "")
        : (base.decisions.find((d) => d.id === edit.decisionId)?.text ?? ""),
  );
  const client = useQueryClient();
  const topics = text
    .split(/\r?\n/)
    .map((t) => t.trim())
    .filter(Boolean);
  const save = useMutation({
    mutationFn: () => {
      const adding = edit.section === "decisions" && !edit.decisionId;
      const body =
        edit.section === "agenda"
          ? { items: topics.map((topic) => ({ topic })) }
          : edit.section === "participants"
            ? { participants: people }
            : { text: text.trim() };
      return api(
        "meetings/" +
          base.meeting.id +
          "/" +
          edit.section +
          (edit.decisionId ? "/" + edit.decisionId : ""),
        adding ? "POST" : "PUT",
        { version: base.meeting.version, ...body },
      );
    },
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["meetings"] });
      close();
    },
  });
  const options = [
    ...accounts,
    ...base.participants
      .filter((p) => !accounts.some((a) => a.id === p.accountId))
      .map((p) => ({ id: p.accountId, email: p.accountId })),
  ];
  function choose(id: string, value: string) {
    setPeople((previous) => [
      ...previous.filter((p) => p.accountId !== id),
      ...(value
        ? [{ accountId: id, attendance: value as Person["attendance"] }]
        : []),
    ]);
  }
  const conflict = save.error instanceof ApiError && save.error.status === 409;
  const valid =
    edit.section === "participants" ||
    (edit.section === "agenda"
      ? topics.every((t) => t.length <= 500)
      : !!text.trim());
  return (
    <form
      className="doc-form"
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate();
      }}
    >
      {edit.section === "participants" ? (
        options.map((a) => (
          <label key={a.id} className="doc-field">
            {a.email}
            <select
              aria-label={a.email}
              value={people.find((p) => p.accountId === a.id)?.attendance ?? ""}
              onChange={(e) => choose(a.id, e.target.value)}
            >
              <option value="">Siyahıda deyil</option>
              {Object.entries(attendance).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </select>
          </label>
        ))
      ) : (
        <label className="doc-field">
          {edit.section === "agenda"
            ? "Gündəlik mövzuları (hər sətirdə bir mövzu, ən çox 500 simvol)"
            : edit.section === "minutes"
              ? "Protokolun mətni"
              : "Qərarın mətni"}
          <textarea
            rows={5}
            maxLength={
              edit.section === "minutes"
                ? 30000
                : edit.section === "decisions"
                  ? 4000
                  : undefined
            }
            value={text}
            onChange={(e) => setText(e.target.value)}
          />
        </label>
      )}
      <div className="doc-toolbar">
        <button
          className="doc-action"
          disabled={!valid || save.isPending || conflict}
        >
          Saxla
        </button>
        <button type="button" className="doc-secondary" disabled={save.isPending} onClick={close}>
          Ləğv et
        </button>
      </div>
      {save.isError && (
        <p role="alert">
          {conflict ? (
            <>
              İclas başqa istifadəçi tərəfindən dəyişdirilib.{" "}
              <button
                type="button"
                className="doc-secondary"
                onClick={async () => {
                  await client.invalidateQueries({ queryKey: ["meetings"] });
                  close();
                }}
              >
                Cari versiyanı aç
              </button>
            </>
          ) : (
            errorText(save.error)
          )}
        </p>
      )}
    </form>
  );
}
function Record({ editor, profile }: { editor: boolean; profile: Profile }) {
  const { id } = useParams();
  const [edit, setEdit] = useState<Edit | null>(null);
  const q = useQuery({
    queryKey: ["meetings", "detail", id],
    queryFn: () => api<Detail>("meetings/" + id),
  });
  const dep = q.data?.meeting.departmentId;
  const accounts = useQuery({
    queryKey: ["meetings", "eligible-participants", dep],
    enabled: editor && !!dep,
    queryFn: () => api<Account[]>("meetings/eligible-participants?departmentId=" + dep),
  });
  if (q.isError)
    return (
      <>
        <Back />
        {q.error instanceof ApiError && q.error.status === 404 ? (
          <p role="alert">İclas tapılmadı və ya giriş icazəniz yoxdur.</p>
        ) : (
          <Failure error={q.error} retry={q.refetch} />
        )}
      </>
    );
  if (!q.data) return <Loading />;
  const d = q.data;
  const sections = Object.keys(labels) as Section[];
  return (
    <>
      <Back />
      <header className="doc-toolbar">
        <div>
          <h2>{d.meeting.title}</h2>
          <time dateTime={d.meeting.startsAt}>
            {date.format(new Date(d.meeting.startsAt))}
          </time>
        </div>
      </header>
      {sections.map((section) => (
        <section key={section} className="panel doc-form">
          <div className="doc-toolbar">
            <h2>{labels[section]}</h2>
            {editor && !edit && (
              <button className="doc-secondary" onClick={() => setEdit({ section })}>
                {section === "decisions"
                  ? "Qərar əlavə et"
                  : labels[section] + " üzrə düzəliş"}
              </button>
            )}
          </div>
          {edit?.section === section ? (
            section === "participants" && accounts.isError ? (
              <Failure error={accounts.error} retry={accounts.refetch} />
            ) : section === "participants" && !accounts.data ? (
              <Loading />
            ) : (
              <Editor
                key={id + section + (edit.decisionId ?? "")}
                initial={d}
                edit={edit}
                accounts={accounts.data ?? []}
                close={() => setEdit(null)}
              />
            )
          ) : section === "agenda" ? (
            d.agenda.length ? (
              <ol className="list-decimal pl-6">
                {d.agenda.map((v, i) => (
                  <li key={i}>{v}</li>
                ))}
              </ol>
            ) : (
              <p>Gündəlik boşdur.</p>
            )
          ) : section === "minutes" ? (
            <p className="whitespace-pre-wrap break-words">
              {d.minutes || "Protokol hələ yazılmayıb."}
            </p>
          ) : section === "participants" ? (
            d.participants.length ? (
              d.participants.map((p) => (
                <div className="data-row" key={p.accountId}>
                  <span>
                    {accounts.data?.find((a) => a.id === p.accountId)?.email ??
                      (p.accountId === profile.id
                        ? profile.userName
                        : p.accountId)}
                  </span>
                  <span>{attendance[p.attendance]}</span>
                </div>
              ))
            ) : (
              <p>İştirakçı əlavə edilməyib.</p>
            )
          ) : d.decisions.length ? (
            d.decisions.map((v) => (
              <div key={v.id} className="data-row">
                <span className="whitespace-pre-wrap break-words">
                  {v.text}
                </span>
                {editor && !edit && (
                  <button
                    className="doc-secondary"
                    onClick={() => setEdit({ section, decisionId: v.id })}
                  >
                    Qərarı dəyiş
                  </button>
                )}
              </div>
            ))
          ) : (
            <p>Qərar yoxdur.</p>
          )}
        </section>
      ))}
    </>
  );
}
export function Meetings({
  editor,
  profile,
}: {
  editor: boolean;
  profile: Profile;
}) {
  return (
    <Routes>
      <Route index element={<List editor={editor} />} />
      <Route
        path="new"
        element={
          editor ? (
            <Create />
          ) : (
            <p role="alert">İclas yaratmaq üçün icazəniz yoxdur.</p>
          )
        }
      />
      <Route
        path=":id"
        element={<Record editor={editor} profile={profile} />}
      />
    </Routes>
  );
}

