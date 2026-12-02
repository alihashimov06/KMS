import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError, errorText } from "./session";
import { Coauthors, type CoauthorSelection } from "./Coauthors";
import { Failure } from "./common";

interface Draft {
  title: string;
  category: string;
  activityDate: string;
  publisher: string;
  description: string;
  authors: string;
}
interface Author { id: string; name: string; isSelf: boolean }
interface Row extends Draft, CoauthorSelection { selected: boolean }
const resource = "scientific-activities";
const normalize = (s: string) => s.trim().replace(/\s+/g, " ").toLocaleLowerCase("az");

export function ResearchImport({ categories }: { categories: Record<string, string> }) {
  const [rows, setRows] = useState<Row[]>([]);
  const [result, setResult] = useState<{ added: number; skipped: number }>();
  const client = useQueryClient();
  const authors = useQuery({ queryKey: [resource, "authors"], queryFn: () => api<Author[]>(resource + "/authors") });
  const choices = Object.entries(categories).filter(([key]) => key !== "Project");
  const preview = useMutation({
    mutationFn: (data: FormData) => api<Draft[]>(resource + "/import/preview", "POST", data),
    onSuccess: drafts => {
      setRows(drafts.map(draft => {
        const names = draft.authors.split(/[,;]/).map(normalize);
        const coauthors = (authors.data ?? []).filter(a => !a.isSelf && names.includes(normalize(a.name))
          && authors.data?.filter(b => normalize(b.name) === normalize(a.name)).length === 1);
        const externalCoauthors = draft.authors.split(/[,;]/).map(s => s.trim()).filter(s => s && !authors.data?.some(a => (a.isSelf || coauthors.includes(a)) && normalize(a.name) === normalize(s)));
        return { ...draft, selected: true, externalCoauthors, coauthorIds: coauthors.map(a => a.id),
          category: choices.find(([key, label]) => normalize(key) === normalize(draft.category) || normalize(label) === normalize(draft.category))?.[0] ?? "" };
      }));
      setResult(undefined);
    },
  });
  const commit = useMutation({
    mutationFn: () => api<{ added: number; skipped: number }>(resource + "/import", "POST",
      rows.filter(r => r.selected).map(({ selected, authors, ...input }) => input)),
    onSuccess: async summary => {
      setResult(summary);
      setRows([]);
      await client.invalidateQueries({ queryKey: [resource] });
    },
  });
  function update(index: number, change: Partial<Row>) {
    setRows(current => current.map((row, i) => index === i ? { ...row, ...change } : row));
  }
  function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setRows([]);
    setResult(undefined);
    commit.reset();
    preview.mutate(new FormData(event.currentTarget));
  }
  return <>
    <Link className="doc-back" to={"/" + resource}>Siyahıya qayıt</Link>
    <form className="panel doc-form" onSubmit={upload}>
      <h2>Elmi işləri fayldan idxal et</h2>
      <label className="doc-field">Excel, Word və ya PDF faylı
        <input type="file" name="file" accept=".xlsx,.docx,.pdf" required />
      </label>
      <p className="muted">XLSX, DOCX və ya mətnli PDF seçin (5 MB, 200 işədək). Cədvəldə “Başlıq”, “Kateqoriya” və “Tarix” sütunları tanınır. Oxunan məlumatları saxlamazdan əvvəl düzəldə bilərsiniz.</p>
      {authors.isError && <Failure error={authors.error} retry={authors.refetch} />}
      <button className="doc-action" disabled={preview.isPending || commit.isPending || !authors.data}>Faylı oxu</button>
      {preview.isError && <p role="alert">{preview.error instanceof ApiError && [400,413,422].includes(preview.error.status)
        ? "Fayl oxunmadı. Formatı və ölçünü yoxlayın. Skan edilmiş PDF üçün əvvəlcə mətni tanıdın (OCR)." : errorText(preview.error)}</p>}
    </form>
    {result && <p role="status">{result.added} iş əlavə edildi. Təkrar qeyd sayı: {result.skipped}.</p>}
    {rows.length > 0 && <form className="panel doc-form" onSubmit={e => { e.preventDefault(); commit.mutate(); }}>
      <h2>Oxunan qeydlər ({rows.length})</h2>
      {rows.map((row, i) => <div className="panel doc-form" key={i}>
        <label><input type="checkbox" checked={row.selected} disabled={commit.isPending} onChange={e => update(i, { selected: e.target.checked })} /> {i + 1}. qeydi idxal et</label>
        <fieldset disabled={!row.selected || commit.isPending} className="doc-form">
          <label className="doc-field">Başlıq<input required maxLength={300} value={row.title} onChange={e => update(i, { title: e.target.value })} /></label>
          <label className="doc-field">Kateqoriya<select required value={row.category} onChange={e => update(i, { category: e.target.value })}>
            <option value="">Seçin</option>{choices.map(([k,v]) => <option key={k} value={k}>{v}</option>)}
          </select></label>
          <label className="doc-field">Çıxış tarixi<input required type="date" value={row.activityDate} onChange={e => update(i, { activityDate: e.target.value })} /></label>
          <label className="doc-field">Nəşriyyat<input maxLength={300} value={row.publisher} onChange={e => update(i, { publisher: e.target.value })} /></label>
          <label className="doc-field">Təsvir<textarea maxLength={4000} value={row.description} onChange={e => update(i, { description: e.target.value })} /></label>
          {row.authors && <p>Fayldakı müəlliflər: {row.authors}</p>}
          <Coauthors authors={authors.data ?? []} value={row} change={change => update(i, change)} />
        </fieldset>
      </div>)}
      {commit.isError && <p role="alert">{errorText(commit.error)} Sahələri yoxlayın.</p>}
      <button className="doc-action" disabled={commit.isPending || !rows.some(r => r.selected)}>Seçilən işləri saxla</button>
    </form>}
  </>;
}
