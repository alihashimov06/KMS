import { useState, type FormEvent } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { ClearFiltersButton, Failure, Loading } from "./common";
import { roles } from "./models";
import { api, ApiError, errorText } from "./session";
interface Member {
  id: string;
  kind: string;
  name: string;
  email: string;
  role: string;
  position: string;
  birthDate: string | null;
  employmentStart: string | null;
}
function fullYears(value: string | null, today: string) {
  if (!value) return null;
  return (
    Number(today.slice(0, 4)) -
    Number(value.slice(0, 4)) -
    (today.slice(5) < value.slice(5) ? 1 : 0)
  );
}
function Edit({ member, close }: { member: Member; close: () => void }) {
  const cache = useQueryClient();
  const save = useMutation({
    mutationFn: (body: object) =>
      api("staff/" + member.kind + "/" + member.id, "PUT", body),
    onSuccess: async () => {
      await cache.invalidateQueries({ queryKey: ["staff"] });
      close();
    },
  });
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const fields = new FormData(e.currentTarget);
    save.mutate({
      name: fields.get("name"),
      birthDate: fields.get("birthDate") || null,
      employmentStart: fields.get("employmentStart") || null,
    });
  }
  return (
    <form onSubmit={submit} className="panel doc-form">
      <h2>{member.name || member.email}</h2>
      {member.kind === "account" && (
        <label className="doc-field">
          Ad və soyad
          <input name="name" defaultValue={member.name} maxLength={300} />
        </label>
      )}
      <label className="doc-field">
        Doğum tarixi
        <input
          type="date"
          name="birthDate"
          defaultValue={member.birthDate ?? ""}
        />
      </label>
      <label className="doc-field">
        İşə başlama tarixi
        <input
          type="date"
          name="employmentStart"
          defaultValue={member.employmentStart ?? ""}
        />
      </label>
      <div className="doc-controls">
        <button className="doc-action" disabled={save.isPending}>
          Saxla
        </button>
        <button type="button" className="doc-secondary" onClick={close}>
          Ləğv et
        </button>
      </div>
      {save.isError && (
        <p role="alert">Tarixləri yoxlayın. {errorText(save.error)}</p>
      )}
    </form>
  );
}
function AddMember({ close, added }: { close: () => void; added: (name: string) => void }) {
  const cache = useQueryClient();
  const create = useMutation({
    mutationFn: (input: { firstName: string; lastName: string; email: string; role: string }) =>
      api("staff", "POST", input),
    onSuccess: async (_, input) => {
      await Promise.all([["staff"], ["scientific-activities"], ["meetings"]].map(queryKey =>
        cache.invalidateQueries({ queryKey })));
      added(input.firstName + " " + input.lastName);
    },
  });
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    const value = (key: string) => String(fields.get(key) ?? "").trim();
    create.mutate({ firstName: value("firstName"), lastName: value("lastName"), email: value("email"), role: value("role") });
  }
  return (
    <form className="panel doc-form" onSubmit={submit}>
      <h2>Əməkdaş əlavə et</h2>
      <label className="doc-field">Ad<input required name="firstName" maxLength={100} /></label>
      <label className="doc-field">Soyad<input required name="lastName" maxLength={100} /></label>
      <label className="doc-field">E-poçt<input required name="email" type="email" maxLength={256} /></label>
      <label className="doc-field">Rol
        <select required name="role" defaultValue="">
          <option value="" disabled>Rol seçin</option>
          <option value="Teacher">Müəllim</option>
          <option value="DepartmentSecretary">Katib</option>
        </select>
      </label>
      {create.isError && <p role="alert">{create.error instanceof ApiError && create.error.status === 409
        ? "Bu e-poçtla qeyd yaratmaq mümkün olmadı. Mövcud hesabı və müəllim profilini yoxlayın."
        : errorText(create.error)}</p>}
      <div className="doc-controls">
        <button className="doc-action" disabled={create.isPending}>Əlavə et</button>
        <button type="button" className="doc-secondary" disabled={create.isPending} onClick={close}>Ləğv et</button>
      </div>
    </form>
  );
}
const emptyFilters = { name: "", role: "", minAge: "", maxAge: "", minYears: "", maxYears: "" };

export function Staff() {
  const [adding, setAdding] = useState(false);
  const [notice, setNotice] = useState("");
  const q = useQuery({
    queryKey: ["staff"],
    queryFn: () => api<Member[]>("staff"),
  });
  const [edit, setEdit] = useState<Member | null>(null);
  const [filters, set] = useState(emptyFilters);
  function change(key: keyof typeof filters, v: string) {
    set({ ...filters, [key]: v });
  }
  const today = new Intl.DateTimeFormat("sv-SE", {
    timeZone: "Asia/Baku",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date());
  const inside = (value: number | null, min: string, max: string) =>
    (!min || (value !== null && value >= Number(min))) &&
    (!max || (value !== null && value <= Number(max)));
  if (q.isError) return <Failure error={q.error} retry={q.refetch} />;
  if (!q.data) return <Loading />;
  if (adding) return <AddMember close={() => setAdding(false)} added={name => {
    set(emptyFilters);
    setAdding(false);
    setNotice(name + " kafedraya əlavə edildi.");
  }} />;
  if (edit) return <Edit member={edit} close={() => setEdit(null)} />;
  const result = q.data.filter(
    (m) =>
      (!filters.role || m.role === filters.role) &&
      [m.name, m.email, m.position]
        .join(" ")
        .toLocaleLowerCase("az")
        .includes(filters.name.trim().toLocaleLowerCase("az")) &&
      inside(fullYears(m.birthDate, today), filters.minAge, filters.maxAge) &&
      inside(
        fullYears(m.employmentStart, today),
        filters.minYears,
        filters.maxYears,
      ),
  );
  return (
    <section className="panel">
      <div className="doc-toolbar">
        <button className="doc-action" onClick={() => { setNotice(""); setAdding(true); }}>Əlavə et</button>
      </div>
      {notice && <p role="status">{notice}</p>}
      <div className="filter-grid">
        <label className="doc-field">
          Ad, e-poçt və ya vəzifə
          <input
            type="search"
            value={filters.name}
            onChange={(e) => change("name", e.target.value)}
          />
        </label>
        <label className="doc-field">
          Rol
          <select aria-label="Rol"
            value={filters.role}
            onChange={(e) => change("role", e.target.value)}
          >
            <option value="">Bütün rollar</option>
            {[...new Set(q.data.map((m) => m.role))].map((r) => (
              <option key={r} value={r}>
                {roles[r] ?? r}
              </option>
            ))}
          </select>
        </label>
        {(["minAge", "maxAge", "minYears", "maxYears"] as const).map((k) => (
          <label key={k} className="doc-field">
            {
              {
                minAge: "Minimum yaş",
                maxAge: "Maksimum yaş",
                minYears: "Minimum iş stajı (il)",
                maxYears: "Maksimum iş stajı (il)",
              }[k]
            }
            <input
              type="number"
              min="0"
              step="1"
              value={filters[k]}
              onChange={(e) => change(k, e.target.value)}
            />
          </label>
        ))}
        <ClearFiltersButton onClick={() => set(emptyFilters)} />
      </div>
      <h2>{result.length} əməkdaş</h2>
      {result.map((m) => (
        <article key={m.kind + m.id} className="doc-record">
          <div className="doc-name">
            <strong>{m.name || m.email}</strong>
            <small>
              {roles[m.role] ?? m.role}
              {m.position && " · " + m.position}
              {m.name && " · " + m.email}
            </small>
            <small>
              Yaş: {fullYears(m.birthDate, today) ?? "—"} · İş stajı:{" "}
              {m.employmentStart
                ? fullYears(m.employmentStart, today) + " il"
                : "—"}
            </small>
          </div>
          <button className="doc-secondary" onClick={() => setEdit(m)}>
            Məlumatları yenilə
          </button>
        </article>
      ))}
    </section>
  );
}
