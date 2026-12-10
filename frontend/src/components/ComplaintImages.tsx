import type { ComplaintImage } from '@/types/complaintTypes'

interface ComplaintImagesProps {
  images: ComplaintImage[]
  /** Đầu chữ `alt`, ví dụ "Ảnh khiếu nại" thành "Ảnh khiếu nại, ảnh 2" (docs/design-system.md mục 9). */
  altPrefix: string
}

/** Ảnh khiếu nại hoặc ảnh bổ sung: URL có chữ ký hết hạn sau 1 giờ; bấm mở ảnh gốc ở tab mới. */
export default function ComplaintImages({ images, altPrefix }: ComplaintImagesProps) {
  if (images.length === 0) return null

  return (
    <ul className="grid grid-cols-3 gap-3 md:grid-cols-5">
      {images.map((image, index) => (
        <li key={image.url} className="aspect-square overflow-hidden rounded-lg border bg-muted">
          <a
            href={image.url}
            target="_blank"
            rel="noreferrer"
            className="block size-full outline-none focus-visible:ring-2 focus-visible:ring-ring"
          >
            <img
              src={image.url}
              alt={`${altPrefix}, ảnh ${index + 1}`}
              loading="lazy"
              className="size-full object-cover"
            />
          </a>
        </li>
      ))}
    </ul>
  )
}
