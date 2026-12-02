import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { Bell, Landmark, Search, Settings2, X } from "lucide-react";
import { roles, type Profile } from "./models";
import { workspaceLinks } from "./workspaceLinks";
import { useDepartments } from "./useDepartments";

export function WorkspaceHeader({ profile }: { profile: Profile }) {
  const departments = useDepartments();
  const dialog = useRef<HTMLDialogElement>(null);
  const [panel, setPanel] = useState<"search" | "settings" | null>(null);
  const searchInput = useRef<HTMLInputElement>(null);
  const [term, setTerm] = useState("");
  const [compact, setCompact] = useState(() => localStorage.getItem("kms-compact-view") === "true");
  const links = workspaceLinks(profile.roles).filter(link =>
    link.label.toLocaleLowerCase("az").includes(term.trim().toLocaleLowerCase("az")));
  useEffect(() => {
    if (panel) dialog.current?.showModal();
    if (panel === "search") searchInput.current?.focus();
  }, [panel]);
  return <div className="workspace-bar" data-compact={compact}>
    <div className="department-name"><Landmark aria-hidden="true" />
      <span>{departments.data?.items.length === 1 ? departments.data.items[0].name : "Kafedra İdarəetmə Sistemi"}</span>
    </div>
    <div className="bar-tools">
      <button type="button" aria-label="Bölmə axtar" onClick={() => { setTerm(""); setPanel("search"); }}><Search /></button>
      <Link to="/notifications" aria-label="Bildiriş qutusunu aç"><Bell /></Link>
      <button type="button" aria-label="Görünüş parametrləri" onClick={() => setPanel("settings")}><Settings2 /></button>
      <span className="account-avatar" title={profile.userName}>{profile.userName.slice(0, 1).toLocaleUpperCase("az")}</span>
    </div>
    <dialog ref={dialog} className="workspace-dialog" aria-labelledby="workspace-dialog-title" onClose={() => setPanel(null)}
      onClick={e => { if (e.target === e.currentTarget) {
        const rect = e.currentTarget.getBoundingClientRect();
        if (e.clientX < rect.left || e.clientX > rect.right || e.clientY < rect.top || e.clientY > rect.bottom) dialog.current?.close();
      } }}>
      <div className="dialog-body">
        <div className="dialog-heading"><h2 id="workspace-dialog-title">{panel === "search" ? "Bölmə axtar" : "Görünüş parametrləri"}</h2>
          <button aria-label="Bağla" onClick={() => dialog.current?.close()}><X /></button></div>
        {panel === "search" ? <>
          <input type="search" aria-label="Bölmənin adı" placeholder="Bölmənin adı" value={term}
            ref={searchInput}
            onChange={event => setTerm(event.target.value)} />
          <div className="module-results">{links.map(({ label, to, icon: Icon }) =>
            <Link key={to} to={to} onClick={() => dialog.current?.close()}><Icon size={18} />{label}</Link>)}
            {!links.length && <p className="muted">Uyğun bölmə tapılmadı.</p>}</div>
        </> : panel === "settings" ? <>
          <p className="muted">{profile.userName} · {profile.roles.map(role => roles[role] ?? role).join(", ")}</p>
          <label className="density-option"><input type="checkbox" checked={compact} onChange={e => {
            setCompact(e.target.checked);
            localStorage.setItem("kms-compact-view", String(e.target.checked));
          }} />Yığcam görünüş</label>
        </> : null}
      </div>
    </dialog>
  </div>;
}
