import { useLocation } from "react-router";

/** Shows a short message passed by the previous screen, e.g. "Page 562 rated Strong…". */
export function FlashMessage() {
  const location = useLocation();
  const message = (location.state as { message?: string } | null)?.message;
  if (!message) return null;
  return <p className="notice" role="status">{message}</p>;
}
