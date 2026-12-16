import { Info, Sparkles } from 'lucide-react'
import { type FormEvent, useState } from 'react'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Field, FieldDescription, FieldLabel } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { Spinner } from '@/components/ui/spinner'
import { useInterpretRoomSearch } from '@/hooks/useInterpretRoomSearch'
import type { RoomSearchParams } from '@/types/roomSearchTypes'
import { fromInterpretedRoomSearchFilters, toRoomSearchQuery } from '@/utils/roomSearchParams'

const MAX_QUERY_LENGTH = 300

interface NaturalRoomSearchBoxProps {
  /** Bộ lọc đang áp dụng, để giữ cách sắp xếp khi câu hỏi không nói. */
  params: RoomSearchParams
  /** Query hiện trên URL; khác query câu hỏi vừa điền thì ẩn dòng "Chưa lọc được theo". */
  currentSearch: string
  onApply: (params: RoomSearchParams) => void
}

/**
 * Ô "Tìm bằng câu hỏi" ở P1, chỉ người đã đăng nhập thấy (docs/frontend-screens.md mục 2, FR-124 – FR-126).
 * Server chỉ trả bộ lọc; ô này điền bộ lọc vào URL, form bộ lọc dựng lại theo URL nên vẫn sửa được, và kết
 * quả vẫn lấy từ `GET /rooms/search` như tìm thường (BR-18). `422`, `503` thì hiện `detail` và để nguyên
 * bộ lọc đang có (BR-20).
 */
export default function NaturalRoomSearchBox({ params, currentSearch, onApply }: NaturalRoomSearchBoxProps) {
  const [query, setQuery] = useState('')
  // Các ý chưa lọc được của lần hỏi gần nhất, kèm query URL mà lần hỏi đó điền vào.
  const [unsupported, setUnsupported] = useState<{ search: string; items: string[] } | null>(null)
  // Query URL lúc gửi câu hỏi; lỗi chỉ hiện khi người dùng chưa đổi bộ lọc sau đó.
  const [submittedSearch, setSubmittedSearch] = useState<string | null>(null)
  const interpret = useInterpretRoomSearch()

  const trimmed = query.trim()
  const canSend = trimmed.length > 0 && trimmed.length <= MAX_QUERY_LENGTH && !interpret.isPending

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    if (!canSend) {
      return
    }
    setSubmittedSearch(currentSearch)
    interpret.mutate(trimmed, {
      onSuccess: ({ filters, unsupported: items }) => {
        const next = fromInterpretedRoomSearchFilters(filters, params)
        setUnsupported({ search: toRoomSearchQuery(next).toString(), items })
        onApply(next)
      },
    })
  }

  // Người dùng sửa bộ lọc sau đó thì dòng này không còn đúng với kết quả đang xem.
  const shownUnsupported = unsupported && unsupported.search === currentSearch ? unsupported.items : []
  const showError = interpret.isError && submittedSearch === currentSearch

  return (
    <form
      onSubmit={handleSubmit}
      className="flex flex-col gap-3 rounded-xl border bg-card p-4 text-card-foreground shadow-sm md:p-5"
      aria-busy={interpret.isPending}
    >
      <Field>
        <FieldLabel htmlFor="natural-search" className="flex items-center gap-2">
          <Sparkles aria-hidden="true" className="size-4 text-primary" />
          Tìm bằng câu hỏi
        </FieldLabel>
        <div className="flex flex-col gap-2 sm:flex-row">
          <Input
            id="natural-search"
            value={query}
            maxLength={MAX_QUERY_LENGTH}
            placeholder="Ví dụ: phòng dưới 3 triệu ở Linh Xuân có gác lửng"
            onChange={(event) => setQuery(event.target.value)}
            aria-describedby="natural-search-hint"
          />
          <Button type="submit" className="sm:w-28" disabled={!canSend}>
            {interpret.isPending ? <Spinner /> : <Sparkles />}
            Tìm
          </Button>
        </div>
        <FieldDescription id="natural-search-hint">
          Hệ thống điền bộ lọc từ câu hỏi của bạn; sau đó bạn vẫn sửa được bộ lọc như bình thường.
        </FieldDescription>
      </Field>

      {showError && <ApiErrorAlert error={interpret.error} trust503Detail />}

      {!interpret.isError && shownUnsupported.length > 0 && (
        <Alert>
          <Info />
          <AlertDescription>
            <p className="wrap-anywhere">Chưa lọc được theo: {shownUnsupported.join(', ')}</p>
          </AlertDescription>
        </Alert>
      )}
    </form>
  )
}
