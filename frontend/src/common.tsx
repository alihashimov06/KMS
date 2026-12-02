import { BookOpen, RotateCcw } from "lucide-react";
import { errorText } from "./session";

export function Brand() {
  return (
    <div className="brand">
      <span className="seal">
        <BookOpen size={23} />
      </span>
      <div>
        <strong>KMS</strong>
        <small>Kafedra İdarəetmə Sistemi</small>
      </div>
    </div>
  );
}
export function Failure({
  error,
  retry,
}: {
  error: unknown;
  retry: () => void;
}) {
  return (
    <div className="feedback" role="alert">
      {errorText(error)}{" "}
      <button onClick={retry}>
        <RotateCcw size={15} /> Yenidən cəhd et
      </button>
    </div>
  );
}
export function Loading() {
  return (
    <p role="status" className="muted">
      Yüklənir…
    </p>
  );
}

export function ClearFiltersButton({ onClick }: { onClick: () => void }) {
  return (
    <button type="button" className="doc-secondary" onClick={onClick}>
      <RotateCcw size={16} aria-hidden="true" /> Filtrləri təmizlə
    </button>
  );
}
