import { createRoot } from "react-dom/client";
import { lazy, Suspense } from "react";
import "./workload/navigation.css";
import {
  BrowserRouter,
  Navigate,
  Route,
  Routes,
  useLocation,
} from "react-router-dom";
import { QueryClientProvider, useQuery } from "@tanstack/react-query";
import Sidebar from "@/components/ui/sidebar";
import { Reports, PersonalReports } from "./Reports";
import { Staff } from "./Staff";
import { Meetings } from "./Meetings";
import { WorkPlans } from "./WorkPlans";
import { Research } from "./Research";
import { Documents } from "./Documents";
import { api, cache, restore, useSession } from "./session";
import { Profile } from "./models";
import { Failure, Loading } from "./common";
import { RoleDashboard } from "./Dashboard";
import { DepartmentPanel } from "./DepartmentPanel";
import { Inbox, AnnouncementForm } from "./Inbox";
import { Login } from "./Login";
import "@fontsource-variable/inter";
import "./style.css";
import "./workspace.css";
import { WorkspaceHeader } from "./WorkspaceHeader";
import { useTouchFeedback } from "./useTouchFeedback";

const Workload = lazy(()=>import("./workload/Workspace"));
function Workspace() {
  const profile = useQuery({
    queryKey: ["me"],
    queryFn: () => api<Profile>("auth/me"),
  });

  const path = useLocation().pathname;
  const workload = path === "/workload" || path.startsWith("/workload/");
  const documents = path.startsWith("/documents");
  const notifications = path === "/notifications";
  const reports = path === "/reports";
  const head = profile.data?.roles.includes("DepartmentHead");
  const staff = path === "/staff";
  const teacher = profile.data?.roles.includes("Teacher");

  const research =
    path === "/scientific-activities" ||
    path.startsWith("/scientific-activities/");
  const canViewDocuments = profile.data?.roles.some(
    (r) => r === "DepartmentSecretary" || r === "DepartmentHead",
  );
  const plans = path === "/work-plans" || path.startsWith("/work-plans/");
  const meetings = path === "/meetings" || path.startsWith("/meetings/");
  const title = meetings
    ? "Kafedra iclasları"
    : plans
      ? "Fərdi iş planları"
      : research
        ? "Elmi fəaliyyət"
        : staff
          ? "Əməkdaşlar"
          : reports
            ? "Hesabatlar"
            : documents
              ? teacher ? "Sənədlər" : "Sənəd dövriyyəsi"
              : notifications
                ? "Bildirişlər"
                : "İş paneli";
  return (
    <div className="workspace">
      <Sidebar profile={profile.data} />
      <main className="content">
        {profile.data && <WorkspaceHeader profile={profile.data} />}
        {!(head && (path === "/" || workload)) && <header className="page-heading">
          <h1>{title}</h1>
        </header>}
        {profile.isError ? (
          <Failure error={profile.error} retry={profile.refetch} />
        ) : !profile.data ? (
          <Loading />
        ) : workload ? (head ? <Suspense fallback={<Loading/>}><Workload/></Suspense> : <p role="alert">Bu bölməyə giriş icazəniz yoxdur.</p>) : meetings ? (
          canViewDocuments || teacher ? (
            <Meetings editor={!!canViewDocuments} profile={profile.data} />
          ) : (
            <p role="alert">İclaslara giriş icazəniz yoxdur.</p>
          )
        ) : plans ? (
          teacher || head ? (
            <WorkPlans head={!!head} />
          ) : (
            <p role="alert">Fərdi iş planlarına giriş icazəniz yoxdur.</p>
          )
        ) : research ? (
          teacher || head ? (
            <Research teacher={!!teacher} />
          ) : (
            <p role="alert">Elmi fəaliyyət qeydlərinə giriş icazəniz yoxdur.</p>
          )
        ) : staff ? (
          head ? (
            <Staff />
          ) : (
            <p role="alert">Bu ekrana giriş icazəniz yoxdur.</p>
          )
        ) : reports ? (
          head ? (
            <Reports />
          ) : (
            <p role="alert">Kafedra hesabatlarına giriş icazəniz yoxdur.</p>
          )
        ) : documents ? (
          canViewDocuments ? (
            <Documents roles={profile.data.roles} />
          ) : teacher && path.replace(/\/$/, "") === "/documents" ? <PersonalReports /> : (
            <p role="alert">Sənəd reyestrinə giriş icazəniz yoxdur.</p>
          )
        ) : (
          <>
            {!notifications && (head ? <DepartmentPanel /> : teacher ? <RoleDashboard role="teacher" /> :
              canViewDocuments ? <RoleDashboard role="secretary" /> : null)}
            {notifications && head && <AnnouncementForm />}
            <Inbox key={notifications ? "inbox" : "dashboard"} />
          </>
        )}
      </main>
    </div>
  );
}
function App() {
  useTouchFeedback();
  const state = useSession();
  if (state === "loading")
    return (
      <main className="waiting">
        <Loading />
      </main>
    );
  if (state === "offline")
    return (
      <main className="waiting">
        <Failure error={new Error()} retry={restore} />
      </main>
    );
  const signed = state === "signedIn";
  return (
    <Routes>
      <Route
        path="/login"
        element={signed ? <Navigate to="/" replace /> : <Login />}
      />
      {[
        "/",
        "/notifications",
        "/documents/*",
        "/reports",
        "/staff",
        "/scientific-activities/*",
        "/work-plans/*",
        "/workload/*",
        "/meetings/*",
      ].map((path) => (
        <Route
          key={path}
          path={path}
          element={signed ? <Workspace /> : <Navigate to="/login" replace />}
        />
      ))}
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
void restore();
createRoot(document.getElementById("root")!).render(
  <QueryClientProvider client={cache}>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </QueryClientProvider>,
);
