import { useEffect, useId, useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, Check, ChevronLeft, ChevronRight } from "lucide-react";
import { api, errorText } from "./session";
import { Page, Notice } from "./models";
import { Failure, Loading } from "./common";

export function Inbox() {
  const [page, setPage] = useState(1);
  const qc = useQueryClient();
  const query = useQuery({
    queryKey: ["inbox", page],
    refetchInterval: 30_000,
    queryFn: () =>
      api<Page<Notice>>(
        `notifications?unreadOnly=true&pageSize=10&page=${page}`,
      ),
  });
  const read = useMutation({
    mutationFn: (id: string) => api("notifications/" + id + "/read", "PUT"),
    onSuccess: async () => {
      if (page > 1 && query.data?.items.length === 1) setPage(page - 1);
      await qc.invalidateQueries({ queryKey: ["inbox"] });
    },
  });
  return (
    <section className="panel inbox" aria-label="Bildirişlər">
      <h3>
        <Bell />
        Oxunmamış bildirişlər {query.data && <em>{query.data.total}</em>}
      </h3>
      {query.isError ? (
        <Failure error={query.error} retry={query.refetch} />
      ) : query.isPending ? (
        <Loading />
      ) : (
        <>
          {query.data.items.length === 0 && (
            <p className="muted">Oxunmamış bildirişiniz yoxdur.</p>
          )}
          {query.data.items.map((n) => (
            <div className="notice" key={n.id}>
              <div>
                {n.kind === "DepartmentAnnouncement" && <small>Kafedra müdirindən</small>}
                <strong>{n.message}</strong>
                <time>
                  {new Intl.DateTimeFormat("az", {
                    dateStyle: "short",
                    timeStyle: "short",
                    timeZone: "Asia/Baku",
                  }).format(new Date(n.createdAt))}
                </time>
              </div>
              <button
                onClick={() => read.mutate(n.id)}
                disabled={read.isPending}
              >
                <Check size={15} />
                Oxunmuş kimi işarələ
              </button>
            </div>
          ))}
          {(page > 1 || query.data.total > 10) && (
            <div className="pager">
              <button
                disabled={page === 1}
                onClick={() => setPage(page - 1)}
                aria-label="Əvvəlki səhifə"
              >
                <ChevronLeft />
              </button>
              {page}
              <button
                disabled={page * 10 >= query.data.total}
                onClick={() => setPage(page + 1)}
                aria-label="Növbəti səhifə"
              >
                <ChevronRight />
              </button>
            </div>
          )}
        </>
      )}
      {read.isError && <p role="alert">{errorText(read.error)}</p>}
    </section>
  );
}

interface Recipient { id: string; name: string; email: string }

function RecipientSearch({ recipients, onSelect }: {
  recipients: Recipient[];
  onSelect: (recipient: Recipient) => void;
}) {
  const id = useId();
  const listId = id + "-list";
  const [search, setSearch] = useState("");
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(-1);
  const term = search.trim().normalize().toLocaleLowerCase("az");
  const options = open && term ? recipients.filter(r => {
    const field = term.includes("@") ? r.email : r.name.trim() || r.email;
    return field.normalize().toLocaleLowerCase("az").startsWith(term);
  }) : [];
  const current = options[active];
  const list = useRef<HTMLUListElement>(null);
  useEffect(() => {
    if (current) list.current?.children[active]?.scrollIntoView({ block: "nearest" });
  }, [active, current]);

  function choose(recipient: Recipient) {
    onSelect(recipient);
    setSearch("");
    setOpen(false);
    setActive(-1);
  }

  return <div className="doc-field recipient-search">
    <label htmlFor={id}>Əməkdaş axtar</label>
    <input id={id} role="combobox" aria-autocomplete="list" autoComplete="off"
      aria-expanded={open && !!term} aria-controls={open && term ? listId : undefined}
      aria-activedescendant={current ? listId + "-" + current.id : undefined}
      placeholder="Ad və ya e-poçt" value={search}
      onFocus={() => setOpen(true)}
      onBlur={() => { setOpen(false); setActive(-1); }}
      onChange={e => { setSearch(e.target.value); setOpen(true); setActive(-1); }}
      onKeyDown={e => {
        if (e.key === "Escape") { setOpen(false); setActive(-1); return; }
        if (!term || e.nativeEvent.isComposing) return;
        if (e.key === "ArrowDown" || e.key === "ArrowUp") {
          e.preventDefault();
          setOpen(true);
          setActive(e.key === "ArrowDown" ? Math.min(active + 1, Math.max(0, options.length - 1)) : Math.max(0, active - 1));
        } else if (e.key === "Enter") {
          e.preventDefault();
          if (current) choose(current);
        }
      }} />
    {open && term && <ul className="recipient-options" role="listbox" id={listId} aria-label="Uyğun əməkdaşlar" ref={list}>
      {options.map(r => <li key={r.id} id={listId + "-" + r.id} role="option" aria-selected={current?.id === r.id}
        onMouseDown={e => e.preventDefault()} onClick={() => choose(r)}>
        <strong>{r.name.trim() || r.email}</strong>{r.name.trim() && <small>{r.email}</small>}
      </li>)}
      {!options.length && <li role="option" aria-disabled="true" aria-selected="false">Uyğun əməkdaş tapılmadı.</li>}
    </ul>}
  </div>;
}

export function AnnouncementForm() {
  const recipients = useQuery({ queryKey: ["notification-recipients"], queryFn: () => api<Recipient[]>("notifications/recipients") });
  const [all, setAll] = useState(false);
  const [selected, setSelected] = useState<string[]>([]);
  const [message, setMessage] = useState("");
  const send = useMutation({
    mutationFn: () => api<{ sent: number }>("notifications/send", "POST", { all, message: message.trim(), recipientIds: all ? [] : selected }),
    onSuccess: () => { setSelected([]); setMessage(""); setAll(false); },
  });
  return <form className="panel doc-form" onSubmit={e => { e.preventDefault(); send.mutate(); }}>
    <h2>Bildiriş göndər</h2>
    <fieldset disabled={send.isPending} className="doc-form">
      <label className="doc-field">Alıcılar<select value={all ? "all" : "selected"} onChange={e => { setAll(e.target.value === "all"); send.reset(); }}>
        <option value="selected">Seçilmiş əməkdaşlar</option><option value="all">Bütün kafedra</option>
      </select></label>
      {!all && <>
        <RecipientSearch recipients={(recipients.data ?? []).filter(r => !selected.includes(r.id))}
          onSelect={r => setSelected(ids => [...ids, r.id])} />
        {selected.map(id => { const r = recipients.data?.find(r => r.id === id); return <div key={id} className="doc-controls">
          <span>{r?.name || r?.email}</span><button type="button" className="doc-secondary" onClick={() => setSelected(selected.filter(s => s !== id))}>Alıcını çıxar</button></div>; })}
      </>}
      <label className="doc-field">Bildirişin mətni<textarea required maxLength={512} value={message} onChange={e => {setMessage(e.target.value); send.reset();}} /></label>
      <button className="doc-action" disabled={!message.trim() || (all ? !recipients.data?.length : !selected.length)}>Göndər</button>
    </fieldset>
    {recipients.isError && <Failure error={recipients.error} retry={recipients.refetch} />}
    {send.isError && <p role="alert">{errorText(send.error)}</p>}
    {send.data && <p role="status">{send.data.sent} əməkdaşa göndərildi.</p>}
  </form>;
}
