/** Pot with a clapperboard as its lid. For yellow backgrounds. Decorative: the name is always next to it. */
export function BrandMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 200 200" aria-hidden="true" className={className}>
      <g className="fill-plum">
        <rect
          x="34"
          y="54"
          width="132"
          height="24"
          rx="6"
          transform="rotate(-16 44 80)"
        />
        <rect x="34" y="80" width="132" height="24" rx="6" />
        <rect x="14" y="118" width="172" height="17" rx="8.5" />
        <path d="M34 109H166V146Q166 178 134 178H66Q34 178 34 146Z" />
      </g>
      <g className="fill-white">
        <path
          d="M58 54h20l-14 24h-20ZM98 54h20l-14 24h-20ZM138 54h20l-14 24h-20Z"
          transform="rotate(-16 44 80)"
        />
        <path d="M44 80h20l14 24h-20ZM84 80h20l14 24h-20ZM124 80h20l14 24h-20Z" />
      </g>
      <path
        d="M89 127 115 143 89 159Z"
        className="fill-brand stroke-brand"
        strokeWidth="7"
        strokeLinejoin="round"
      />
    </svg>
  );
}
