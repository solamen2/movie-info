import { Component, type ReactNode } from "react";
import { Link } from "react-router-dom";

import "./shared.css";

interface ErrorBoundaryProps {
  // What to show in place of the children once showing them has failed
  fallback: ReactNode;
  // When this changes, the children are something else than what failed (a
  // new page, another item), and get shown again
  resetKey: unknown;
  children: ReactNode;
}

interface ErrorBoundaryState {
  failed: boolean;
  resetKey: unknown;
}

// Keeps an error thrown while rendering its children (data in a form no
// component expected, say) from taking the whole app off the screen, which is
// what React does with an error nothing catches: the fallback is shown in the
// children's place, and everything around the boundary carries on. React only
// offers this to class components.
class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  static getDerivedStateFromError(): Partial<ErrorBoundaryState> {
    return { failed: true };
  }

  static getDerivedStateFromProps(
    props: ErrorBoundaryProps,
    state: ErrorBoundaryState,
  ): ErrorBoundaryState | null {
    return props.resetKey === state.resetKey
      ? null
      : { failed: false, resetKey: props.resetKey };
  }

  state: ErrorBoundaryState = { failed: false, resetKey: this.props.resetKey };

  render() {
    return this.state.failed ? this.props.fallback : this.props.children;
  }
}

interface PageErrorBoundaryProps {
  // The current history entry (the location's key): going anywhere else
  // shows the page again
  resetKey: string;
  children: ReactNode;
}

// Around the page as a whole: the footer stays, and the page offers the two
// ways out that don't depend on what failed.
export function PageErrorBoundary({
  resetKey,
  children,
}: PageErrorBoundaryProps) {
  return (
    <ErrorBoundary
      resetKey={resetKey}
      fallback={
        <div className="reference-page" role="alert">
          <h1>Something went wrong</h1>
          <p>This page could not be shown.</p>
          <p className="error-actions">
            <button
              type="button"
              onClick={() => {
                window.location.reload();
              }}
            >
              Reload
            </button>
            <Link to="/search">Back to Search</Link>
          </p>
        </div>
      }
    >
      {children}
    </ErrorBoundary>
  );
}

interface PanelErrorBoundaryProps {
  // The kind of item the panel shows, e.g. "TV season"
  what: string;
  // What identifies the item: a panel for another item starts afresh
  resetKey: string;
  children: ReactNode;
}

// Around one detail panel, so that a panel that can't be shown leaves the
// search page (and any panel it is nested in) usable.
export function PanelErrorBoundary({
  what,
  resetKey,
  children,
}: PanelErrorBoundaryProps) {
  return (
    <ErrorBoundary
      resetKey={resetKey}
      fallback={
        <div className="detail-panel">
          <p className="error-message" role="alert">
            Something went wrong showing this {what}.
          </p>
        </div>
      }
    >
      {children}
    </ErrorBoundary>
  );
}
