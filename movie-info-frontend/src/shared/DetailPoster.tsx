interface DetailPosterProps {
  // The image's URL; null or "" when the item has none
  src: string | null | undefined;
  alt: string;
  // An extra class for an image of another shape than a poster (e.g. a TV
  // episode's still)
  className?: string;
}

// The image at the top of a detail panel, or its "No image" placeholder.
function DetailPoster({ src, alt, className }: DetailPosterProps) {
  const classes = `detail-poster${className ? ` ${className}` : ""}`;
  return src ? (
    <img src={src} alt={alt} className={classes} />
  ) : (
    <div className={`${classes} card-image-placeholder`}>No image</div>
  );
}

export default DetailPoster;
