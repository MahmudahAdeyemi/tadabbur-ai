interface Props {
  verseKey: string;
  bookmarked: boolean;
  onToggle: (verseKey: string) => void;
}

export function BookmarkButton({ verseKey, bookmarked, onToggle }: Props) {
  return (
    <button
      type="button"
      className={bookmarked ? "bookmark-btn bookmark-btn--on" : "bookmark-btn"}
      aria-pressed={bookmarked}
      aria-label={bookmarked ? `Remove bookmark from ${verseKey}` : `Bookmark ${verseKey}`}
      title={bookmarked ? "Bookmarked" : "Bookmark this verse"}
      onClick={() => onToggle(verseKey)}
    >
      {bookmarked ? "★ Saved" : "☆ Bookmark"}
    </button>
  );
}
