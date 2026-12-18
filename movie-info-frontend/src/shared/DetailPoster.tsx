import { getImdbImageSources } from "../utilities/utilities";

// The widest a poster is shown (see .detail-poster in shared.css)
const POSTER_WIDTH = 240;

interface DetailPosterProps {
  // The image's URL; null or "" when the item has none
  src?: string | null | undefined;
  // An image from IMDb, instead of `src`: it is asked for at the size it is
  // shown at, and its place is held at the right height while it loads, so
  // that what is below it doesn't jump
  image?: { imageURL: string; width: number; height: number } | null;
  alt: string;
  // An extra class for an image of another shape than a poster (e.g. a TV
  // episode's still)
  className?: string;
}

// The image at the top of a detail panel, or its "No image" placeholder.
function DetailPoster({ src, image, alt, className }: DetailPosterProps) {
  const classes = `detail-poster${className ? ` ${className}` : ""}`;
  if (image) {
    return (
      <img
        {...getImdbImageSources(image, "width", POSTER_WIDTH)}
        alt={alt}
        width={image.width}
        height={image.height}
        className={classes}
      />
    );
  }
  return src ? (
    <img src={src} alt={alt} className={classes} />
  ) : (
    <div className={`${classes} card-image-placeholder`}>No image</div>
  );
}

export default DetailPoster;
