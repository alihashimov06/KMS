import { useState, type FormEvent } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { ArrowRight, Eye, EyeOff } from "lucide-react";
import { login, errorText, ApiError, passwordRequest } from "./session";
import { Brand } from "./common";

const schema = z.object({
  email: z.email("Düzgün e-poçt ünvanı yazın."),
  password: z.string().min(1, "Şifrənizi yazın."),
});
function PasswordSetup({ close }: { close: (completed: boolean) => void }) {
  const [email, setEmail] = useState("");
  const [sent, setSent] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    setError("");
    setBusy(true);
    try {
      if (sent) {
        await passwordRequest("reset-password", { email: email.trim(), token: String(fields.get("token")).trim(), newPassword: fields.get("password") });
        close(true);
      } else {
        await passwordRequest("forgot-password", { email: email.trim() });
        setSent(true);
      }
    } catch (e) {
      if (!sent && e instanceof ApiError && e.status === 503) {
        setError("Hazırda e-poçt kodu göndərmək mümkün deyil. Bir qədər sonra yenidən cəhd edin və ya KMS administratoruna müraciət edin.");
      } else if (sent && e instanceof ApiError && e.status === 400) {
        setError("Kodu və şifrənin tələblərə uyğunluğunu yoxlayın.");
      } else {
        setError(errorText(e));
      }
    } finally {
      setBusy(false);
    }
  }
  return <form onSubmit={submit}>
    <h1>Şifrə təyin et</h1>
    <label htmlFor="setup-email">E-poçt ünvanı</label>
    <input id="setup-email" type="email" autoComplete="email" required maxLength={256} value={email} readOnly={sent} onChange={e => setEmail(e.target.value)} />
    {sent && <>
      <p className="muted">Bu ünvana bağlı aktiv hesab varsa, təlimat e-poçtunuza göndəriləcək.</p>
      <label htmlFor="setup-token">E-poçtdakı kod</label>
      <input id="setup-token" name="token" autoComplete="one-time-code" required maxLength={2048} />
      <label htmlFor="setup-password">Yeni şifrə</label>
      <input id="setup-password" name="password" type="password" autoComplete="new-password" minLength={12} maxLength={1024} required />
      <p className="muted">Ən azı 12 simvol, böyük və kiçik hərf, rəqəm və xüsusi simvol istifadə edin.</p>
    </>}
    {error && <p role="alert">{error}</p>}
    <button className="primary" disabled={busy}>{sent ? "Şifrəni saxla" : "Kod istə"}</button>
    <button className="doc-secondary" type="button" disabled={busy} onClick={() => close(false)}>Girişə qayıt</button>
  </form>;
}

export function Login() {
  const [setup, setSetup] = useState(false);
  const [completed, setCompleted] = useState(false);
  const [visible, setVisible] = useState(false);
  const [error, setError] = useState("");
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema) });
  return (
    <main className="login">
      <aside className="login-art">
        <Brand />
        <div className="architectural" aria-hidden="true">
          {Array.from({ length: 10 }, (_, i) => (
            <i
              key={i}
              style={{ left: i * 8 + "%", height: 47 + i * 4 + "%" }}
            />
          ))}
        </div>
      </aside>
      <section className="login-panel">
        {setup ? <PasswordSetup close={done => { setSetup(false); setCompleted(done); }} /> : <form
          noValidate
          onSubmit={handleSubmit(async (values) => {
            setError("");
            try {
              await login(values.email.trim(), values.password);
            } catch (e) {
              setError(errorText(e));
            }
          })}
        >
          <h1>Hesaba giriş</h1>
          {completed && <p role="status">Şifrə saxlanıldı. Yeni şifrənizlə daxil olun.</p>}
          <p className="muted">Kafedra hesabınızla daxil olun.</p>
          <label htmlFor="email">E-poçt ünvanı</label>
          <input
            id="email"
            autoComplete="username"
            type="email"
            {...register("email")}
            aria-invalid={!!errors.email}
          />
          {errors.email && <p role="alert">{errors.email.message}</p>}
          <label htmlFor="password">Şifrə</label>
          <div className="password">
            <input
              id="password"
              type={visible ? "text" : "password"}
              autoComplete="current-password"
              {...register("password")}
              aria-invalid={!!errors.password}
            />
            <button
              type="button"
              aria-label={visible ? "Şifrəni gizlət" : "Şifrəni göstər"}
              onClick={() => setVisible(!visible)}
            >
              {visible ? <EyeOff size={18} /> : <Eye size={18} />}
            </button>
          </div>
          {errors.password && <p role="alert">{errors.password.message}</p>}
          {error && <p role="alert">{error}</p>}
          <button className="primary" disabled={isSubmitting}>
            {isSubmitting ? "Giriş edilir…" : "Daxil ol"}
            <ArrowRight size={17} />
          </button>
          <button type="button" className="doc-secondary" onClick={() => { setError(""); setCompleted(false); setSetup(true); }}>İlk giriş və ya şifrə bərpası</button>
        </form>}
      </section>
    </main>
  );
}
