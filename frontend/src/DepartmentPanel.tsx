import { useQuery } from "@tanstack/react-query";
import { BookOpen, FileClock, FileText, NotebookPen, UsersRound, type LucideIcon } from "lucide-react";
import { Link } from "react-router-dom";
import type { ReactNode } from "react";
import { Failure, Loading } from "./common";
import { loadPages } from "./loadPages";
import type { Dashboard } from "./models";
import { api } from "./session";
import { useDepartments } from "./useDepartments";

const researchGroups = [
  ["article", "Məqalə", "#8153bf"], ["conference", "Konfrans", "#b69aeb"],
  ["book", "Kitab", "#5abfb3"], ["teachingAid", "Dərs vəsaiti", "#f5b383"],
  ["grant", "Qrant", "#85a7df"], ["methodicalInstruction", "Metodik göstəriş", "#d68daa"],
  ["methodicalGuide", "Metodik vəsait", "#a7ae73"], ["project", "Layihə (arxiv)", "#9292a2"],
] as const;
const planGroups = [
  ["Draft", "Qaralama", "#bea1ef"], ["Submitted", "Göndərilib", "#a2bff3"],
  ["ReturnedForRevision", "Düzəlişdə", "#77cdbd"], ["Approved", "Təsdiqlənib", "#f5b88d"],
] as const;
interface Year { id: string; name: string; startsOn: string; endsOn: string }
interface Plan { id: string; status: string }

function ResearchChart({ stats }: { stats: Dashboard["scientificActivities"] }) {
  const groups = researchGroups.filter(([key]) => stats[key] > 0);
  let angle = 0;
  const segments = groups.map(([key, , color]) => {
    const start = angle;
    angle += 360 * stats[key] / stats.total;
    const middle = (start + angle) * Math.PI / 360;
    return { key, color, start, end: angle, fraction: stats[key] / stats.total,
      x: 50 + 39 * Math.sin(middle), y: 50 - 39 * Math.cos(middle) };
  });
  const stops = segments.map(s => s.color + " " + s.start + "deg " + s.end + "deg");
  return <article className="overview-panel">
    <h2>Elmi fəaliyyətin bölgüsü</h2>
    <div className="research-plot">
      <div className="research-ring" aria-hidden="true"
        style={stops.length ? { background: "conic-gradient(" + stops.join(",") + ")" } : undefined}>
        <div><strong>{stats.total}</strong><span>elmi iş</span></div>
        {segments.filter(s => s.fraction >= 0.08).map(s =>
          <b key={s.key} className="ring-share" style={{ left: s.x + "%", top: s.y + "%",
            color: s.key === "article" ? "#fff" : "#291f32" }}>
            {new Intl.NumberFormat("az", { maximumFractionDigits: 1 }).format(s.fraction * 100)}%
          </b>)}
      </div>
      {groups.length ? <dl className="research-key">{groups.map(([key, label, color]) =>
        <div key={key}><dt><i style={{ background: color }} />{label}</dt><dd>{stats[key]}</dd></div>
      )}</dl> : <p className="muted">Hələ elmi fəaliyyət qeydi yoxdur.</p>}
    </div>
  </article>;
}

function PlanChart({ plans }: { plans: Plan[] }) {
  const counts = new Map<string, number>();
  for (const plan of plans) counts.set(plan.status, (counts.get(plan.status) ?? 0) + 1);
  const peak = Math.max(4, ...counts.values());
  const step = Math.ceil(peak / 4);
  return <div className="plan-plot" aria-label="Planların statuslar üzrə sayı">
    <div className="chart-scale" aria-hidden="true">{[4, 3, 2, 1, 0].map(tick => <span key={tick}>{tick * step}</span>)}</div>
    <div className="plan-bars">{planGroups.map(([key, label, color]) => {
      const count = counts.get(key) ?? 0;
      return <div className="plan-column" key={key}>
        <div className="plan-bar" style={{ height: (100 * count / (4 * step)) + "%", background: color }}>
          <strong>{count}</strong>
        </div><span>{label}</span>
      </div>;
    })}</div>
  </div>;
}

function Metric({ label, value, detail, icon: Icon, tone, to }: {
  label: string; value: ReactNode; detail: string; icon: LucideIcon; tone: string; to: string;
}) {
  return <Link to={to} className={"overview-metric " + tone}>
    <span className="metric-icon"><Icon size={24} aria-hidden="true" /></span>
    <div><h2>{label}</h2><strong>{value}</strong><small>{detail}</small></div>
  </Link>;
}

export function DepartmentPanel() {
  const departments = useDepartments();
  const department = departments.data?.items[0];
  const stats = useQuery({ queryKey: ["dashboard", department?.id], enabled: !!department,
    queryFn: () => api<Dashboard>(`departments/${department!.id}/dashboard`) });
  const staff = useQuery({ queryKey: ["staff"], enabled: !!department, queryFn: () => api<{ id: string }[]>("staff") });
  const years = useQuery({ queryKey: ["plan-years"], enabled: !!department, queryFn: () => loadPages<Year>("academic-years") });
  const date = stats.data?.asOfDate;
  const year = years.data?.find(y => date && y.startsOn <= date && date <= y.endsOn);
  const plans = useQuery({ queryKey: ["work-plans", "list", "overview", year?.id], enabled: !!year,
    queryFn: () => loadPages<Plan>("work-plans", { academicYearId: year!.id }) });
  const data = stats.data;
  const missingYear = years.isSuccess && !year && !!date;
  const planCount = missingYear ? "—" : plans.data?.length ?? "—";
  return <section className="department-overview" aria-label="Kafedra göstəriciləri">
    <div className="overview-title"><h1>Kafedra İdarəetmə Paneli</h1>
      {year && <span className="year-badge"><i />{year.name}{/^\d{4}\s*[-/–]\s*\d{4}$/.test(year.name) ? " tədris ili" : ""}</span>}
    </div>
    {departments.isError ? <Failure error={departments.error} retry={departments.refetch} /> :
      departments.isSuccess && !department ? <p>Kafedra tapılmadı.</p> :
      stats.isError ? <Failure error={stats.error} retry={stats.refetch} /> : !data ? <Loading /> : <>
        <div className="overview-metrics">
          <Metric label="Əməkdaşlar" value={staff.data?.length ?? "—"} detail="Kafedra üzrə" icon={UsersRound} tone="violet" to="/staff" />
          <Metric label="Elmi fəaliyyət" value={data.scientificActivities.total} detail="Qeydə alınmış işlər" icon={BookOpen} tone="mint" to="/scientific-activities" />
          <Metric label="Fərdi iş planları" value={planCount} detail="Cari tədris ili" icon={NotebookPen} tone="blue" to="/work-plans" />
          <Metric label="Gözləyən sənədlər" value={data.pendingDocumentCount} detail="Müdirin təsdiqində" icon={FileClock} tone="peach" to="/documents" />
        </div>
        {staff.isError && <Failure error={staff.error} retry={staff.refetch} />}
        <div className="overview-charts">
          <ResearchChart stats={data.scientificActivities} />
          <article className="overview-panel"><h2>Fərdi iş planlarının vəziyyəti</h2>
            {years.isError ? <Failure error={years.error} retry={years.refetch} /> :
              plans.isError ? <Failure error={plans.error} retry={plans.refetch} /> :
              missingYear ? <p className="muted">Cari tarix üçün tədris ili təyin edilməyib.</p> :
              plans.data ? <PlanChart plans={plans.data} /> : <Loading />}
          </article>
        </div>
        <article className="overview-panel pending-panel">
          <div className="pending-heading"><h2>Yoxlamada olan sənədlər</h2><Link to="/documents">Reyestrə bax</Link></div>
          {data.pendingDocuments.length ? data.pendingDocuments.map(doc =>
            <Link className="pending-row" key={doc.id} to={"/documents/" + doc.id}>
              <FileText size={19} /><span>{doc.title}</span><small>Versiya {doc.version}</small>
            </Link>) : <p className="muted">Təsdiq gözləyən sənəd yoxdur.</p>}
        </article>
      </>}
  </section>;
}
