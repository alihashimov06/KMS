import { useEffect, useId, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { api } from "./session";

export interface CoauthorSelection { coauthorIds: string[]; externalCoauthors: string[] }
interface Author { id: string; name: string; isSelf?: boolean }
export const normalizeName = (value: string) => value.trim().replace(/\s+/g, " ").toLocaleLowerCase("az");
export function useCoauthorNames() {
  return useQuery({ queryKey: ["scientific-activities", "coauthor-names"], queryFn: () => api<string[]>("scientific-activities/coauthor-names") });
}
export function Coauthors({ authors, value, change }: {
  authors: Author[]; value: CoauthorSelection; change: (value: CoauthorSelection) => void;
}) {
  const extra = useCoauthorNames();
  const [text, setText] = useState("");
  const input = useRef<HTMLInputElement>(null);
  const id = useId();
  const term = normalizeName(text);
  const selected = [...value.coauthorIds.map(key => ({ id: key, name: authors.find(a => a.id === key)?.name ?? key })),
    ...value.externalCoauthors.map(name => ({ id: "", name }))];
  const used = new Set([...selected.map(a => normalizeName(a.name)), ...authors.filter(a => a.isSelf).map(a => normalizeName(a.name))]);
  const matches = authors.filter(a => !a.isSelf && !value.coauthorIds.includes(a.id) && normalizeName(a.name).includes(term));
  const known = new Set(authors.map(a => normalizeName(a.name)));
  const other = (extra.data ?? []).filter(n => !known.has(normalizeName(n)) && !used.has(normalizeName(n)) && normalizeName(n).includes(term));
  const exact = matches.filter(a => normalizeName(a.name) === term);
  function add(name: string, key?: string) {
    change(key ? { ...value, coauthorIds: [...value.coauthorIds, key] } : { ...value, externalCoauthors: [...value.externalCoauthors, name.trim()] });
    setText("");
    input.current?.focus();
  }
  useEffect(() => { input.current?.setCustomValidity(term ? "Adı əlavə edin və ya sahəni təmizləyin." : ""); }, [term]);
  return <fieldset className="coauthors doc-form">
    <legend>Həmmüəlliflər</legend>
    {selected.map(a => <div className="doc-controls" key={a.id || a.name}><span>{a.name}</span>
      <button type="button" className="doc-secondary" aria-label={a.name + " adını çıxar"} onClick={() => change(a.id
        ? { ...value, coauthorIds: value.coauthorIds.filter(key => key !== a.id) }
        : { ...value, externalCoauthors: value.externalCoauthors.filter(name => name !== a.name) })}>Çıxar</button>
    </div>)}
    <label className="doc-field" htmlFor={id}>Həmmüəllifin adı</label>
    <input id={id} ref={input} value={text} maxLength={200} autoComplete="off" placeholder="Ad və soyad yazın"
      onChange={e => setText(e.target.value)} onKeyDown={e => {
        if (e.key !== "Enter") return;
        e.preventDefault();
        if (term && exact.length === 1) add(exact[0].name, exact[0].id);
        else if (term && !exact.length && !used.has(term)) add(text);
      }} />
    {term && <div className="doc-controls">
      {matches.slice(0,8).map(a => <button type="button" className="doc-secondary" key={a.id} onClick={() => add(a.name,a.id)}>{a.name}</button>)}
      {other.slice(0,8).map(name => <button type="button" className="doc-secondary" key={name} onClick={() => add(name)}>{name}</button>)}
      {!used.has(term) && !exact.length && !other.some(n => normalizeName(n) === term) &&
        <button type="button" className="doc-secondary" onClick={() => add(text)}>“{text.trim()}” adını əlavə et</button>}
      {used.has(term) && <span>Bu müəllif artıq qeyddədir.</span>}
    </div>}
  </fieldset>;
}
