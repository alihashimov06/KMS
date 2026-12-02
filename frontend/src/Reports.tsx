import { useMutation } from "@tanstack/react-query";
import { Download, Microscope } from "lucide-react";
import { Failure, Loading } from "./common";
import { downloadFile } from "./download";
import { ApiError, errorText } from "./session";
import { useDepartments } from "./useDepartments";

const reports = [
  {
    path: "scientific-activities",
    title: "Elmi fəaliyyət",
    icon: Microscope,
    columns: "Müəlliflər, kateqoriya, çıxış tarixi və nəşriyyat",
  },
];

function ReportCard({
  report,
  departmentId,
}: {
  report: (typeof reports)[number];
  departmentId?: string;
}) {
  const download = useMutation({
    mutationFn: (format: "pdf" | "xlsx") =>
      downloadFile(
        departmentId ? `departments/${departmentId}/reports/${report.path}?format=${format}` : `scientific-activities/my-report?format=${format}`,
        departmentId ? `${report.path}-${departmentId}.${format}` : `elmi-islerim.${format}`,
      ),
  });
  const Icon = report.icon;
  return (
    <article className="panel" aria-labelledby={report.path}>
      <h3 id={report.path}>
        <Icon />
        {report.title}
      </h3>
      <p className="muted">{report.columns}</p>
      <div className="doc-controls">
        {(["pdf", "xlsx"] as const).map((format) => (
          <button
            key={format}
            className={format === "pdf" ? "doc-action" : "doc-secondary"}
            disabled={download.isPending}
            onClick={() => download.mutate(format)}
          >
            <Download size={16} />
            {format === "pdf" ? "PDF" : "Excel"} endir
          </button>
        ))}
      </div>
      {download.isPending && (
        <p role="status" className="muted">
          Fayl hazırlanır…
        </p>
      )}
      {download.isError && (
        <p role="alert">
          {download.error instanceof ApiError && download.error.status === 404
            ? "Kafedra tapılmadı və ya bu hesabata girişiniz yoxdur."
            : errorText(download.error)}
        </p>
      )}
    </article>
  );
}

export function PersonalReports() {
  return <section><h2>Elmi işlərim</h2><ReportCard report={reports[0]} /></section>;
}

export function Reports() {
  const departments = useDepartments();
  if (departments.isPending) return <Loading />;
  if (departments.isError)
    return <Failure error={departments.error} retry={departments.refetch} />;
  const department = departments.data.items[0];
  if (!department) return <p>Kafedra tapılmadı.</p>;
  return (
    <section aria-label="Kafedra hesabatları">
      <h2>{department.name}</h2>
      <div className="columns">
        {reports.map((report) => (
          <ReportCard
            key={report.path}
            report={report}
            departmentId={department.id}
          />
        ))}
      </div>
    </section>
  );
}
