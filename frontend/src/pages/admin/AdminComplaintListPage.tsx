import { ShieldAlert } from 'lucide-react'
import { Link, useSearchParams } from 'react-router'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import PageHeader from '@/components/PageHeader'
import StatusBadge from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty'
import { Field, FieldLabel } from '@/components/ui/field'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import {
  Pagination,
  PaginationContent,
  PaginationItem,
  PaginationNext,
  PaginationPrevious,
} from '@/components/ui/pagination'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAdminComplaintList } from '@/hooks/useAdminComplaintList'
import {
  COMPLAINT_CATEGORIES,
  COMPLAINT_STATUSES,
  COMPLAINT_TARGET_TYPES,
  type AdminComplaintListItem,
} from '@/types/complaintTypes'
import { COMPLAINT_CATEGORY_LABELS, COMPLAINT_TARGET_TYPE_LABELS } from '@/utils/complaintLabels'
import {
  parseAdminComplaintFilters,
  toAdminComplaintListParams,
  toAdminComplaintQuery,
  type AdminComplaintFilters,
} from '@/utils/complaintListParams'
import { formatDateTime } from '@/utils/formatDateTime'
import { getStatusDisplay } from '@/utils/statusLabels'

/**
 * AD5 — Khiếu nại (docs/frontend-screens.md mục 7): mới gửi trước, mặc định chỉ hiện khiếu nại cần Admin xử lý. Bộ
 * lọc và trang nằm trên query của URL để quay lại từ trang chi tiết vẫn giữ chỗ đang xem, và AD1 mở thẳng được danh
 * sách đã lọc.
 */
export default function AdminComplaintListPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const filters = parseAdminComplaintFilters(searchParams)
  const listQuery = useAdminComplaintList(toAdminComplaintListParams(filters))
  const listSearch = toAdminComplaintQuery(filters).toString()

  // Đổi bộ lọc thì về trang 1, vì số trang của bộ lọc mới khác. Đọc qua hàm parse nên giá trị ô chọn luôn hợp lệ.
  const changeFilter = (key: 'status' | 'category' | 'targetType', value: string) => {
    const next = toAdminComplaintQuery({ ...filters, page: 1 })
    next.set(key, value)
    setSearchParams(toAdminComplaintQuery(parseAdminComplaintFilters(next)), { replace: true })
  }

  return (
    <section className="flex flex-col gap-6">
      <PageHeader title="Khiếu nại" description="Khiếu nại của Người thuê và Chủ trọ, mới gửi xếp trước." />

      <div className="grid gap-4 md:grid-cols-3">
        <Field>
          <FieldLabel htmlFor="statusFilter">Trạng thái</FieldLabel>
          <NativeSelect
            id="statusFilter"
            className="w-full"
            value={filters.status ?? ''}
            onChange={(event) => changeFilter('status', event.target.value)}
          >
            <NativeSelectOption value="">Chờ xử lý, Đang xem xét</NativeSelectOption>
            <NativeSelectOption value="all">Tất cả trạng thái</NativeSelectOption>
            {COMPLAINT_STATUSES.map((value) => (
              <NativeSelectOption key={value} value={value}>
                {getStatusDisplay('complaint', value).label}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>
        <Field>
          <FieldLabel htmlFor="categoryFilter">Loại vi phạm</FieldLabel>
          <NativeSelect
            id="categoryFilter"
            className="w-full"
            value={filters.category ?? ''}
            onChange={(event) => changeFilter('category', event.target.value)}
          >
            <NativeSelectOption value="">Tất cả loại vi phạm</NativeSelectOption>
            {COMPLAINT_CATEGORIES.map((value) => (
              <NativeSelectOption key={value} value={value}>
                {COMPLAINT_CATEGORY_LABELS[value]}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>
        <Field>
          <FieldLabel htmlFor="targetTypeFilter">Đối tượng</FieldLabel>
          <NativeSelect
            id="targetTypeFilter"
            className="w-full"
            value={filters.targetType ?? ''}
            onChange={(event) => changeFilter('targetType', event.target.value)}
          >
            <NativeSelectOption value="">Tất cả đối tượng</NativeSelectOption>
            {COMPLAINT_TARGET_TYPES.map((value) => (
              <NativeSelectOption key={value} value={value}>
                {COMPLAINT_TARGET_TYPE_LABELS[value]}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>
      </div>

      {listQuery.isPending ? (
        <ComplaintListSkeleton />
      ) : listQuery.isLoadingError ? (
        <ApiErrorAlert error={listQuery.error} onRetry={() => void listQuery.refetch()} />
      ) : (
        <>
          {/* Lần tải lại lỗi (quay lại tab) thì giữ danh sách cũ, chỉ báo lỗi kèm nút thử lại. */}
          {listQuery.isRefetchError && (
            <ApiErrorAlert error={listQuery.error} onRetry={() => void listQuery.refetch()} />
          )}
          {listQuery.data.items.length === 0 ? (
            <ComplaintListEmpty
              filters={filters}
              isPastLastPage={filters.page > 1 && listQuery.data.totalItems > 0}
            />
          ) : (
            <>
              <ComplaintCards complaints={listQuery.data.items} listSearch={listSearch} />
              <ComplaintTable complaints={listQuery.data.items} listSearch={listSearch} />
              <ComplaintPagination
                page={listQuery.data.page}
                totalPages={listQuery.data.totalPages}
                filters={filters}
              />
            </>
          )}
        </>
      )}
    </section>
  )
}

interface ComplaintListViewProps {
  complaints: AdminComplaintListItem[]
  /** Query đang xem, gửi kèm sang trang chi tiết để nút quay lại giữ nguyên. */
  listSearch: string
}

function accusedName(complaint: AdminComplaintListItem): string {
  return complaint.accused?.fullName ?? 'Không có'
}

/** Dưới `xl`: mỗi khiếu nại một thẻ, bấm cả thẻ để mở chi tiết; bảng bảy cột không vừa khi có sidebar. */
function ComplaintCards({ complaints, listSearch }: ComplaintListViewProps) {
  return (
    <ul className="flex flex-col gap-3 xl:hidden">
      {complaints.map((complaint) => (
        <li key={complaint.id}>
          <Link
            to={`/admin/complaints/${complaint.id}`}
            state={{ listSearch }}
            className="flex flex-col gap-2 rounded-xl border bg-card p-4 text-card-foreground shadow-sm outline-none focus-visible:ring-2 focus-visible:ring-ring"
          >
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="font-semibold">
                #{complaint.id} · {COMPLAINT_CATEGORY_LABELS[complaint.category]}
              </span>
              <StatusBadge kind="complaint" status={complaint.status} />
            </div>
            <p className="text-sm wrap-anywhere">{complaint.targetLabel}</p>
            <p className="text-sm text-muted-foreground wrap-anywhere">
              Người gửi: {complaint.complainant.fullName} · Bị khiếu nại: {accusedName(complaint)}
            </p>
            <p className="text-sm text-muted-foreground tabular-nums">Gửi {formatDateTime(complaint.createdAt)}</p>
          </Link>
        </li>
      ))}
    </ul>
  )
}

/** Từ `xl`: bảng; mã khiếu nại là liên kết tới trang chi tiết. */
function ComplaintTable({ complaints, listSearch }: ComplaintListViewProps) {
  return (
    <div className="hidden overflow-hidden rounded-xl border bg-card shadow-sm xl:block">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className="px-4">Mã</TableHead>
            <TableHead>Loại vi phạm</TableHead>
            <TableHead>Đối tượng</TableHead>
            <TableHead>Người gửi</TableHead>
            <TableHead>Bị khiếu nại</TableHead>
            <TableHead>Trạng thái</TableHead>
            <TableHead className="px-4">Ngày gửi</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {complaints.map((complaint) => (
            <TableRow key={complaint.id}>
              <TableCell className="px-4 py-3">
                <Link
                  to={`/admin/complaints/${complaint.id}`}
                  state={{ listSearch }}
                  aria-label={`Mở khiếu nại #${complaint.id}`}
                  className="font-semibold tabular-nums underline-offset-4 hover:underline"
                >
                  #{complaint.id}
                </Link>
              </TableCell>
              <TableCell className="py-3 whitespace-normal">{COMPLAINT_CATEGORY_LABELS[complaint.category]}</TableCell>
              <TableCell className="py-3 whitespace-normal wrap-anywhere">{complaint.targetLabel}</TableCell>
              <TableCell className="py-3 whitespace-normal wrap-anywhere">{complaint.complainant.fullName}</TableCell>
              <TableCell className="py-3 whitespace-normal wrap-anywhere">{accusedName(complaint)}</TableCell>
              <TableCell className="py-3">
                <StatusBadge kind="complaint" status={complaint.status} />
              </TableCell>
              <TableCell className="px-4 py-3 tabular-nums">{formatDateTime(complaint.createdAt)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  )
}

interface ComplaintPaginationProps {
  page: number
  totalPages: number
  filters: AdminComplaintFilters
}

/** Chỉ hiện khi có từ 2 trang; giữ nguyên bộ lọc khi chuyển trang. */
function ComplaintPagination({ page, totalPages, filters }: ComplaintPaginationProps) {
  if (totalPages <= 1) {
    return null
  }

  const pageLink = (target: number) => ({ search: toAdminComplaintQuery({ ...filters, page: target }).toString() })

  return (
    <Pagination>
      <PaginationContent className="gap-2">
        {page > 1 && (
          <PaginationItem>
            <PaginationPrevious to={pageLink(page - 1)} />
          </PaginationItem>
        )}
        <PaginationItem className="px-2 text-sm text-muted-foreground tabular-nums">
          Trang {page} / {totalPages}
        </PaginationItem>
        {page < totalPages && (
          <PaginationItem>
            <PaginationNext to={pageLink(page + 1)} />
          </PaginationItem>
        )}
      </PaginationContent>
    </Pagination>
  )
}

interface ComplaintListEmptyProps {
  filters: AdminComplaintFilters
  /** Trang trên URL vượt quá số trang hiện có (khiếu nại vừa được xử lý, đường dẫn cũ). */
  isPastLastPage: boolean
}

function ComplaintListEmpty({ filters, isPastLastPage }: ComplaintListEmptyProps) {
  if (isPastLastPage) {
    return (
      <Empty className="border">
        <EmptyHeader>
          <EmptyTitle>Trang này không còn khiếu nại nào</EmptyTitle>
        </EmptyHeader>
        <EmptyContent>
          <Button asChild variant="outline">
            <Link to={{ search: toAdminComplaintQuery({ ...filters, page: 1 }).toString() }}>Về trang đầu</Link>
          </Button>
        </EmptyContent>
      </Empty>
    )
  }

  const isDefault = !filters.status && !filters.category && !filters.targetType
  const isUnfiltered = filters.status === 'all' && !filters.category && !filters.targetType

  return (
    <Empty className="border">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <ShieldAlert />
        </EmptyMedia>
        <EmptyTitle>
          {isUnfiltered
            ? 'Chưa có khiếu nại nào'
            : isDefault
              ? 'Không có khiếu nại nào cần xử lý'
              : 'Không có khiếu nại nào khớp bộ lọc'}
        </EmptyTitle>
        {isUnfiltered && (
          <EmptyDescription>Người thuê, Chủ trọ gửi khiếu nại thì khiếu nại hiện ở đây.</EmptyDescription>
        )}
      </EmptyHeader>
      {!isUnfiltered && (
        <EmptyContent>
          <Button asChild variant="outline">
            <Link to={{ search: 'status=all' }}>Xem tất cả khiếu nại</Link>
          </Button>
        </EmptyContent>
      )}
    </Empty>
  )
}

function ComplaintListSkeleton() {
  return (
    <div className="flex flex-col gap-3" aria-busy="true">
      {Array.from({ length: 3 }, (_, index) => (
        <div key={index} className="flex flex-col gap-2 rounded-xl border bg-card p-4">
          <div className="flex justify-between gap-3">
            <Skeleton className="h-4 w-1/3" />
            <Skeleton className="h-5 w-20" />
          </div>
          <Skeleton className="h-4 w-1/2" />
          <Skeleton className="h-4 w-1/4" />
        </div>
      ))}
    </div>
  )
}
