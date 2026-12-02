import { useEffect, useRef, useState } from "react";
import { NavLink, useLocation } from "react-router-dom";
import { ChevronDown, ChevronLeft, LogOut, Menu, X } from "lucide-react";
import { pages } from "../../workload/model";
import { useMutation } from "@tanstack/react-query";
import { workspaceLinks } from "../../workspaceLinks";
import { Brand } from "../../common";
import { roles, type Profile } from "../../models";
import { logout, errorText } from "../../session";

export default function Sidebar({ profile }: { profile?: Profile }) {
  const [compact, setCompact] = useState(false);
  const [mobile, setMobile] = useState(
    () => matchMedia("(max-width: 1023px)").matches,
  );
  const dialog = useRef<HTMLDialogElement>(null);
  const path = useLocation().pathname;
  const search = useLocation().search;
  const [workOpen, setWorkOpen] = useState(path.startsWith("/workload"));
  useEffect(()=>{if(path.startsWith("/workload"))setWorkOpen(true);},[path]);
  const leave = useMutation({ mutationFn: logout });
  useEffect(() => {
    const media = matchMedia("(max-width: 1023px)");
    const change = () => setMobile(media.matches);
    media.addEventListener("change", change);
    return () => media.removeEventListener("change", change);
  }, []);
  useEffect(() => {
    dialog.current?.close();
  }, [path]);
  const links = workspaceLinks(profile?.roles ?? []);
  const narrow = compact && !mobile;
  const content = (
    <>
      <div className="rail-head">
        <Brand />
        {mobile ? (
          <button
            aria-label="Menyunu bağla"
            onClick={() => dialog.current?.close()}
          >
            <X size={18} />
          </button>
        ) : (
          <button
            aria-label={narrow ? "Menyunu genişləndir" : "Menyunu daralt"}
            aria-expanded={!narrow}
            onClick={() => setCompact(!compact)}
          >
            <ChevronLeft size={16} />
          </button>
        )}
      </div>
      <nav aria-label="Əsas menyu">
        {links
          .map(({ to, label, icon: Icon }) => to === "/workload" ? <div className="wl-nav" key={to}>
            <button type="button" aria-label={label} aria-expanded={workOpen && !narrow} title={label}
              onClick={()=>{if(narrow){setCompact(false);setWorkOpen(true);}else setWorkOpen(!workOpen);}}>
              <Icon size={19}/><span>{label}</span><ChevronDown size={14} className="wl-chevron"/>
            </button>
            <div className="wl-subnav" inert={!workOpen || narrow} data-open={workOpen && !narrow}><div>
              {pages.map(([key,text])=><NavLink key={key} end to={to+(key?"/"+key:"")+(path.startsWith(to)?search:"")} onClick={()=>dialog.current?.close()}>{text}</NavLink>)}
            </div></div>
          </div> : (
            <NavLink
              key={to}
              to={to}
              end={to === "/"}
              aria-label={label}
              title={narrow ? label : undefined}
              onClick={() => dialog.current?.close()}
            >
              <Icon size={19} />
              <span>{label}</span>
            </NavLink>
          ))}
      </nav>
      <footer className="rail-account">
        {profile && (
          <div className="rail-identity">
            <b aria-hidden="true">
              {profile.userName.slice(0, 1).toLocaleUpperCase("az")}
            </b>
            <div>
              <strong title={profile.userName}>{profile.userName}</strong>
              <small>
                {profile.roles.map((r) => roles[r] ?? r).join(", ")}
              </small>
            </div>
          </div>
        )}
        <button
          aria-label="Çıxış"
          title="Çıxış"
          disabled={leave.isPending}
          onClick={() => leave.mutate()}
        >
          <LogOut size={17} />
          <span>Çıxış</span>
        </button>
        {leave.isError && <p role="alert">{errorText(leave.error)}</p>}
      </footer>
    </>
  );
  if (mobile)
    return (
      <>
        <button
          className="rail-launch"
          aria-label="Menyunu aç"
          aria-haspopup="dialog"
          onClick={() => dialog.current?.showModal()}
        >
          <Menu size={21} />
        </button>
        <dialog
          ref={dialog}
          aria-label="Naviqasiya"
          className="rail-dialog"
          onClick={(e) => {
            if (
              e.target === e.currentTarget &&
              e.clientX >= e.currentTarget.getBoundingClientRect().right
            )
              dialog.current?.close();
          }}
        >
          <div className="rail">{content}</div>
        </dialog>
      </>
    );
  return (
    <aside className={"rail desktop-rail" + (narrow ? " compact" : "")}>
      {content}
    </aside>
  );
}
