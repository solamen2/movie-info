interface DetailPanelStatusProps {
  // Why the panel's data could not be loaded, or "" while it is loading
  error: string;
  // The kind of item being loaded, e.g. "TV season"
  what: string;
}

// What a detail panel shows in place of its item until the item has loaded:
// that it is loading, or why it could not be.
function DetailPanelStatus({ error, what }: DetailPanelStatusProps) {
  return (
    <div className="detail-panel">
      {error ? (
        <p className="error-message" role="alert">
          {error}
        </p>
      ) : (
        <p className="detail-loading" role="status">
          Loading {what} details…
        </p>
      )}
    </div>
  );
}

export default DetailPanelStatus;
