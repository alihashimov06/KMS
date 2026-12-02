import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { Files, Microscope, CalendarDays, NotebookPen, Archive, ChevronRight, type LucideIcon } from "lucide-react";
import { api } from "./session";
import type { Page } from "./models";
import { Failure, Loading } from "./common";
interface PanelEntry {
  id: string;
  title: string;
}

function usePanelPage(resource: string) {
  return useQuery({
    queryKey: [resource.split("/")[0], "list", "dashboard", resource],
    queryFn: () => api<Page<PanelEntry>>(resource + "?page=1&pageSize=3"),
  });
}

function Overview({ title, resource, mainLabel, secondaryLabel, secondaryResource,
  mainIcon: MainIcon, secondaryIcon: SecondaryIcon, actionLabel, actionPath, emptyText }: {
  title: string; resource: string; mainLabel: string; secondaryLabel: string; secondaryResource: string;
  mainIcon: LucideIcon; secondaryIcon: LucideIcon; actionLabel: string; actionPath: string; emptyText: string;
}) {
  const main = usePanelPage(resource);
  const secondary = usePanelPage(secondaryResource);
  const meetings = usePanelPage("meetings");
  const meetingLabel = resource === "documents" ? "Kafedra iclasları" : "İştirak etdiyim iclaslar";
  const metrics = [
    { label: mainLabel, query: main, path: resource, Icon: MainIcon },
    { label: secondaryLabel, query: secondary, path: secondaryResource, Icon: SecondaryIcon },
    { label: meetingLabel, query: meetings, path: "meetings", Icon: CalendarDays },
  ];
  const lists = [
    { label: mainLabel, query: main, path: resource, Icon: MainIcon, empty: emptyText },
    { label: meetingLabel, query: meetings, path: "meetings", Icon: CalendarDays, empty: "Göstəriləcək iclas yoxdur." },
  ];
  return <section aria-label={title}>
    <div className="section-line"><h2>{title}</h2><Link className="doc-action" to={actionPath}>{actionLabel}</Link></div>
    <div className="metrics">
      {metrics.map(({ path, Icon, label, query }) => <article key={path}>
        <Link className="metric-link" to={"/" + path} aria-label={label} aria-describedby={query.data ? "total-" + path : undefined}>
          <Icon aria-hidden="true" /><span>{label}</span>
          {query.data ? <strong id={"total-" + path}>{query.data.total}</strong> : !query.isError && <Loading />}
        </Link>
        {query.isError && <Failure error={query.error} retry={query.refetch} />}
      </article>)}
    </div>
    <div className="columns">
      {lists.map(({ label, query, path, Icon, empty }) => <article className="panel" key={path}>
        <h3><Icon aria-hidden="true" />{label}</h3>
        {query.data && (query.data.items.length ? query.data.items.map(item =>
          <Link className="data-row dashboard-row" key={item.id} to={"/" + path + "/" + item.id}>
            {item.title}<ChevronRight size={16} aria-hidden="true" />
          </Link>
        ) : <p className="muted">{empty}</p>)}
      </article>)}
    </div>
  </section>;
}

export function RoleDashboard({ role }: { role: "teacher" | "secretary" }) {
  return role === "teacher" ?
    <Overview title="Müəllimin iş paneli" resource="scientific-activities" mainLabel="Elmi fəaliyyət qeydlərim"
      secondaryLabel="Fərdi iş planlarım" secondaryResource="work-plans" mainIcon={Microscope} secondaryIcon={NotebookPen}
      actionLabel="Elmi fəaliyyət əlavə et" actionPath="/scientific-activities/new" emptyText="Hələ elmi fəaliyyət qeydiniz yoxdur." /> :
    <Overview title="Katibin iş paneli" resource="documents" mainLabel="Aktiv sənədlər"
      secondaryLabel="Arxiv sənədləri" secondaryResource="documents/archive" mainIcon={Files} secondaryIcon={Archive}
      actionLabel="Sənəd əlavə et" actionPath="/documents/new" emptyText="Kafedranın aktiv sənədi yoxdur." />;
}
