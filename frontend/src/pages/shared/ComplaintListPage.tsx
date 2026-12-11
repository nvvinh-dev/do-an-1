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
import { useComplaintList } from '@/hooks/useComplaintList'
import { COMPLAINT_STATUSES, type ComplaintListItem } from '@/types/complaintTypes'
import { COMPLAINT_CATEGORY_LABELS } from '@/utils/complaintLabels'
import {
  parseComplaintFilters,
  toComplaintListParams,
  toComplaintQuery,
  type ComplaintFilters,
} from '@/utils/complaintListParams'
import { formatDate } from '@/utils/formatDate'
import { getStatusDisplay } from '@/utils/statusLabels'

/**
 * S3 — Khiếu nại của tôi (docs/frontend-screens.md mục 4): mới gửi trước, lọc theo trạng thái hoặc Đang mở (ba trạng
 * thái chưa kết thúc). Không có nút tạo: khiếu nại luôn gửi từ trang của đối tượng. Bộ lọc và trang nằm trên query
 * của URL để quay lại từ trang chi tiết vẫn giữ chỗ đang xem.
 */
export default function ComplaintListPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const filters = parseComplaintFilters(searchParams)
  const listQuery = useComplaintList(toComplaintListParams(filters))
  const listSearch = toComplaintQuery(filters).toString()

  // Đổi bộ lọc thì về trang 1, vì số trang của trạng thái mới khác. Đọc qua hàm parse nên giá trị luôn hợp lệ.
  const changeStatus = (value: string) => {
    setSearchParams(toComplaintQuery(parseComplaintFilters(new URLSearchParams({ status: value }))), {
      replace: true,
    })
  }

  return (
    <section className="flex flex-col gap-6">
      <PageHeader
        title="Khiếu nại của tôi"
        description="Khiếu nại bạn đã gửi tới Admin, mới gửi xếp trước. Gửi khiếu nại từ trang của đối tượng có vấn đề."
      />

      <Field className="md:max-w-xs">
        <FieldLabel htmlFor="statusFilter">Trạng thái</FieldLabel>
        <NativeSelect
          id="statusFilter"
          className="w-full"
          value={filters.status ?? ''}
          onChange={(event) => changeStatus(event.target.value)}
        >
          <NativeSelectOption value="">Tất cả trạng thái</NativeSelectOption>
          <NativeSelectOption value="open">Đang mở</NativeSelectOption>
          {COMPLAINT_STATUSES.map((value) => (
            <NativeSelectOption key={value} value={value}>
              {getStatusDisplay('complaint', value).label}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </Field>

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
              <ComplaintPagination page={listQuery.data.page} totalPages={listQuery.data.totalPages} filters={filters} />
            </>
          )}
        </>
      )}
    </section>
  )
}

interface ComplaintListViewProps {
  complaints: ComplaintListItem[]
  /** Query đang xem, gửi kèm sang trang chi tiết để nút quay lại giữ nguyên. */
  listSearch: string
}

/** Dưới `md`: mỗi khiếu nại một thẻ, bấm cả thẻ để mở chi tiết. */
function ComplaintCards({ complaints, listSearch }: ComplaintListViewProps) {
  return (
    <ul className="flex flex-col gap-3 md:hidden">
      {complaints.map((complaint) => (
        <li key={complaint.id}>
          <Link
            to={`/complaints/${complaint.id}`}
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
            <p className="text-sm text-muted-foreground tabular-nums">Gửi ngày {formatDate(complaint.createdAt)}</p>
          </Link>
        </li>
      ))}
    </ul>
  )
}

/** Từ `md`: bảng; mã khiếu nại là liên kết tới trang chi tiết. */
function ComplaintTable({ complaints, listSearch }: ComplaintListViewProps) {
  return (
    <div className="hidden overflow-hidden rounded-xl border bg-card shadow-sm md:block">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className="px-4">Mã</TableHead>
            <TableHead>Loại vi phạm</TableHead>
            <TableHead>Đối tượng</TableHead>
            <TableHead>Trạng thái</TableHead>
            <TableHead className="px-4">Ngày gửi</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {complaints.map((complaint) => (
            <TableRow key={complaint.id}>
              <TableCell className="px-4 py-3">
                <Link
                  to={`/complaints/${complaint.id}`}
                  state={{ listSearch }}
                  aria-label={`Mở khiếu nại #${complaint.id}`}
                  className="font-semibold tabular-nums underline-offset-4 hover:underline"
                >
                  #{complaint.id}
                </Link>
              </TableCell>
              <TableCell className="py-3 whitespace-normal">{COMPLAINT_CATEGORY_LABELS[complaint.category]}</TableCell>
              <TableCell className="py-3 whitespace-normal wrap-anywhere">{complaint.targetLabel}</TableCell>
              <TableCell className="py-3">
                <StatusBadge kind="complaint" status={complaint.status} />
              </TableCell>
              <TableCell className="px-4 py-3 tabular-nums">{formatDate(complaint.createdAt)}</TableCell>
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
  filters: ComplaintFilters
}

/** Chỉ hiện khi có từ 2 trang; giữ nguyên bộ lọc khi chuyển trang. */
function ComplaintPagination({ page, totalPages, filters }: ComplaintPaginationProps) {
  if (totalPages <= 1) {
    return null
  }

  const pageLink = (target: number) => ({ search: toComplaintQuery({ ...filters, page: target }).toString() })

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
  filters: ComplaintFilters
  /** Trang trên URL vượt quá số trang hiện có (khiếu nại vừa đổi trạng thái, đường dẫn cũ). */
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
            <Link to={{ search: toComplaintQuery({ ...filters, page: 1 }).toString() }}>Về trang đầu</Link>
          </Button>
        </EmptyContent>
      </Empty>
    )
  }

  if (filters.status) {
    return (
      <Empty className="border">
        <EmptyHeader>
          <EmptyMedia variant="icon">
            <ShieldAlert />
          </EmptyMedia>
          <EmptyTitle>
            {filters.status === 'open'
              ? 'Không có khiếu nại nào đang mở'
              : `Không có khiếu nại nào ở trạng thái ${getStatusDisplay('complaint', filters.status).label.toLowerCase()}`}
          </EmptyTitle>
        </EmptyHeader>
        <EmptyContent>
          <Button asChild variant="outline">
            <Link to={{ search: '' }}>Xem tất cả khiếu nại</Link>
          </Button>
        </EmptyContent>
      </Empty>
    )
  }

  return (
    <Empty className="border">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <ShieldAlert />
        </EmptyMedia>
        <EmptyTitle>Bạn chưa gửi khiếu nại nào</EmptyTitle>
        <EmptyDescription>
          Gặp vấn đề với phòng, hợp đồng, hóa đơn hay sự cố thì mở trang đó và bấm Gửi khiếu nại để Admin xem xét.
        </EmptyDescription>
      </EmptyHeader>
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
