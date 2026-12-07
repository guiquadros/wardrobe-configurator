// Formify brand mark, using the rectangle geometry published at formify.com/icon.svg. The light blocks are
// outlined so the mark reads on the light studio background, as in Formify's print logo.
export function FormifyMark({ className }: { className?: string }) {
  return (
    <svg className={className} viewBox="-1 -1 43 34" fill="none" aria-hidden="true">
      <g fill="#fbfaf7" stroke="var(--ink)" strokeWidth="1.2">
        <rect x="11.0811" width="11.0811" height="11.0345" rx="2" />
        <rect x="11.0811" y="26.4844" width="11.0811" height="5.51724" rx="2" />
        <rect x="24.3779" y="13.2422" width="8.31081" height="11.0345" rx="2" />
      </g>
      <g fill="var(--formify-green)">
        <rect y="13.2422" width="22.1622" height="11.0345" rx="2" />
        <rect x="24.3779" width="16.6216" height="11.0345" rx="2" />
      </g>
    </svg>
  );
}
