import { ClipboardCheck } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'
import { toast } from 'sonner'
import ApiErrorAlert from '@/components/ApiErrorAlert'
import BackLink from '@/components/BackLink'
import BillingQueueRow from '@/components/BillingQueueRow'
import ConfirmDialog from '@/components/ConfirmDialog'
import PageHeader from '@/components/PageHeader'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty'
import { Field, FieldLabel } from '@/components/ui/field'
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { Spinner } from '@/components/ui/spinner'
import { useBillingQueue } from '@/hooks/useBillingQueue'
import { useInvoiceMutation } from '@/hooks/useInvoiceMutation'
import { usePropertyList } from '@/hooks/usePropertyList'
import { getApiErrorInfo } from '@/lib/apiError'
import { createInvoice, issueInvoice } from '@/services/invoiceService'
import type { BillingQueueItem, PeriodicInvoiceRequest } from '@/types/invoiceTypes'
import {
  billingRowKey,
  emptyBillingRow,
  formatBillingBatchSummary,
  getBillingRow,
  getBillingRowState,
  toBillingInvoiceRequest,
  type BillingFormValues,
} from '@/utils/billingForm'
import { runSequentially, type SequentialResult } from '@/utils/runSequentially'

/** Lỗi của một dòng, giữ cả mã phòng để vẫn báo được khi dòng đã rời danh sách sau lúc tải lại. */
interface RowError {
  roomCode: string
  message: string
}

interface SaveJob {
  item: BillingQueueItem
  request: PeriodicInvoiceRequest
}

interface IssueJob {
  item: BillingQueueItem
  invoiceId: number
}

/**
 * Khóa của nháp vừa lưu: hợp đồng kèm kỳ của dòng lúc lưu. Hợp đồng chậm lập nhiều kỳ quay lại danh sách với kỳ kế
 * tiếp sau khi phát hành nháp; kỳ khác nên không khớp nháp cũ đã phát hành.
 */
function savedDraftKey(item: BillingQueueItem): string {
  return `${item.contractId}:${item.periodStart}`
}

function parsePropertyId(value: string | null): number | undefined {
  return value !== null && /^\d+$/.test(value) ? Number(value) : undefined
}

/**
 * L12 — Chốt số tháng này (docs/frontend-screens.md mục 6): nhập chỉ số cho nhiều phòng trên một màn, lưu nháp rồi
 * phát hành nhiều hóa đơn một lượt. API không có endpoint ghi hàng loạt, nên mỗi lượt gọi lần lượt
 * `POST /contracts/{id}/invoices` hoặc `POST /invoices/{id}/issue` cho từng dòng: dòng lỗi giữ `detail` tại dòng,
 * các dòng khác vẫn chạy. Dòng đã lưu hoặc đã phát hành được nhớ ngay trên màn, nên bấm lại không gửi lại dù danh
 * sách chưa tải lại xong. Mọi số tiền do server tính; tiền điện nước tạm tính chỉ để đối chiếu (mục 1).
 */
export default function BillingPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const propertyId = parsePropertyId(searchParams.get('propertyId'))
  const queueQuery = useBillingQueue(propertyId)
  const propertiesQuery = usePropertyList(false)

  const { control, trigger, getValues, getFieldState, setValue } = useForm<BillingFormValues>({
    mode: 'onTouched',
    defaultValues: { rows: {} },
  })
  const formValues = useWatch({ control })

  // Hóa đơn nháp vừa lưu ở lượt trước, theo hợp đồng và kỳ (`savedDraftKey`); hóa đơn vừa phát hành. Danh sách tải lại
  // xong thì hai tập này trùng với dữ liệu server, giữ lại cũng không sao.
  const [savedDrafts, setSavedDrafts] = useState<ReadonlyMap<string, number>>(new Map())
  const [issuedIds, setIssuedIds] = useState<ReadonlySet<number>>(new Set())
  const [selectedIds, setSelectedIds] = useState<ReadonlySet<number>>(new Set())
  const [rowErrors, setRowErrors] = useState<ReadonlyMap<number, RowError>>(new Map())
  const [notice, setNotice] = useState<string | null>(null)
  const [uploadingCount, setUploadingCount] = useState(0)
  const [isIssueDialogOpen, setIsIssueDialogOpen] = useState(false)

  const recordResults = <T extends { item: BillingQueueItem }>(results: SequentialResult<T>[]) => {
    setRowErrors((current) => {
      const next = new Map(current)
      for (const { item, ok, error } of results) {
        if (ok) next.delete(item.item.contractId)
        else next.set(item.item.contractId, { roomCode: item.item.roomCode, message: getApiErrorInfo(error).message })
      }
      return next
    })
  }

  const saveMutation = useInvoiceMutation(
    (jobs: SaveJob[]) =>
      runSequentially(jobs, async (job) => {
        const invoice = await createInvoice(job.item.contractId, job.request)
        // Ghi nhận ngay từng dòng xong, để lượt bị ngắt giữa chừng cũng không gửi lại dòng đã lưu.
        setSavedDrafts((current) => new Map(current).set(savedDraftKey(job.item), invoice.id))
        // Xóa ô nhập của dòng đã lưu, để kỳ kế tiếp của hợp đồng (nếu còn) quay lại với ô trống, không mang số kỳ này.
        setValue(`rows.${billingRowKey(job.item.contractId)}`, emptyBillingRow())
      }),
    {
      onSuccess: (results) => {
        recordResults(results)
        const failed = results.filter((result) => !result.ok).length
        const message = formatBillingBatchSummary('save', results.length - failed, failed)
        if (failed === 0) toast.success(message)
        else toast.warning(message)
      },
    },
  )

  const issueMutation = useInvoiceMutation(
    (jobs: IssueJob[]) =>
      runSequentially(jobs, async (job) => {
        await issueInvoice(job.invoiceId)
        setIssuedIds((current) => new Set(current).add(job.invoiceId))
      }),
    {
      onSuccess: (results) => {
        recordResults(results)
        setSelectedIds((current) => {
          const next = new Set(current)
          results.filter((result) => result.ok).forEach((result) => next.delete(result.item.invoiceId))
          return next
        })
        setIsIssueDialogOpen(false)
        const failed = results.filter((result) => !result.ok).length
        const message = formatBillingBatchSummary('issue', results.length - failed, failed)
        if (failed === 0) toast.success(message)
        else toast.warning(message)
      },
    },
  )

  const isRunning = saveMutation.isPending || issueMutation.isPending
  const queue = queueQuery.data ?? []
  const draftIdOf = (item: BillingQueueItem) => item.draftInvoiceId ?? savedDrafts.get(savedDraftKey(item)) ?? null
  // Nháp vừa phát hành rời danh sách ngay, không chờ tải lại.
  const rows = queue.filter((item) => {
    const draftId = draftIdOf(item)
    return draftId === null || !issuedIds.has(draftId)
  })
  const newRows = rows.filter((item) => draftIdOf(item) === null)
  const draftRows = rows.filter((item) => draftIdOf(item) !== null)
  const readyCount = newRows.filter(
    (item) => getBillingRowState(getBillingRow(formValues, item.contractId), item) === 'ready',
  ).length
  const selectedJobs: IssueJob[] = draftRows
    .map((item) => ({ item, invoiceId: draftIdOf(item)! }))
    .filter((job) => selectedIds.has(job.invoiceId))
  const allDraftsSelected = draftRows.length > 0 && selectedJobs.length === draftRows.length
  const rowIds = new Set(rows.map((item) => item.contractId))
  // Chỉ xét khi danh sách đã tải xong: lúc đang tải, dòng nào cũng chưa có nên lỗi nào cũng giống như đã rời danh sách.
  const orphanErrors =
    queueQuery.isSuccess && !queueQuery.isFetching
      ? [...rowErrors].filter(([contractId]) => !rowIds.has(contractId))
      : []

  // Form ở chế độ `onTouched` và nút lưu gọi `trigger()` thay cho `handleSubmit`, nên ô báo lỗi lúc lưu mà chưa rời lần
  // nào không tự kiểm lại khi gõ. Dòng đang có ô lỗi thì kiểm lại cả hai ô sau mỗi lần sửa, để lỗi mất ngay khi nhập
  // đúng và lỗi "ô còn lại bắt buộc" cũng cập nhật theo.
  const revalidateRow = (contractId: number) => {
    const key = billingRowKey(contractId)
    const names = [`rows.${key}.currentElectricityIndex`, `rows.${key}.currentWaterIndex`] as const
    if (names.some((name) => getFieldState(name).invalid)) void trigger([...names])
  }

  const handleSave = async () => {
    if (isRunning || uploadingCount > 0) return
    setNotice(null)
    // Hiện lỗi ở mọi ô nhập dở; dòng sai không gửi nhưng không chặn các dòng đã đủ.
    await trigger()
    const values = getValues()
    const jobs = newRows
      .filter((item) => getBillingRowState(getBillingRow(values, item.contractId), item) === 'ready')
      .map((item) => ({ item, request: toBillingInvoiceRequest(getBillingRow(values, item.contractId)) }))
    if (jobs.length === 0) {
      setNotice('Chưa có phòng nào nhập đủ chỉ số điện và nước hợp lệ.')
      return
    }
    saveMutation.mutate(jobs)
  }

  const setSelected = (invoiceId: number, selected: boolean) =>
    setSelectedIds((current) => {
      const next = new Set(current)
      if (selected) next.add(invoiceId)
      else next.delete(invoiceId)
      return next
    })

  const setPropertyFilter = (value: string) => {
    const next = new URLSearchParams(searchParams)
    if (value) next.set('propertyId', value)
    else next.delete('propertyId')
    setSearchParams(next, { replace: true })
    // Lỗi của khu cũ không còn dòng để hiện; xóa để chúng không thành "đã rời danh sách" ở khu mới.
    setRowErrors(new Map())
    setNotice(null)
  }

  return (
    <section className="flex flex-col gap-6">
      <BackLink to="/landlord/invoices">Hóa đơn</BackLink>
      <PageHeader
        title="Chốt số tháng này"
        description="Nhập chỉ số điện nước của các phòng, lưu nháp rồi phát hành nhiều hóa đơn một lượt. Người thuê chỉ thấy hóa đơn sau khi phát hành."
      />

      <Field className="md:max-w-xs">
        <FieldLabel htmlFor="billingPropertyFilter">Khu trọ</FieldLabel>
        <NativeSelect
          id="billingPropertyFilter"
          className="w-full"
          value={propertyId ?? ''}
          disabled={propertiesQuery.isPending || isRunning}
          onChange={(event) => setPropertyFilter(event.target.value)}
        >
          <NativeSelectOption value="">Tất cả khu trọ</NativeSelectOption>
          {propertiesQuery.data?.map((property) => (
            <NativeSelectOption key={property.id} value={property.id}>
              {property.name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </Field>

      {orphanErrors.length > 0 && (
        <Alert variant="destructive">
          <AlertTitle>Một số phòng không lưu hoặc phát hành được và đã rời danh sách</AlertTitle>
          <AlertDescription>
            <ul className="list-disc pl-4">
              {orphanErrors.map(([contractId, error]) => (
                <li key={contractId}>
                  Phòng {error.roomCode}: {error.message}
                </li>
              ))}
            </ul>
          </AlertDescription>
        </Alert>
      )}

      {queueQuery.isPending ? (
        <BillingSkeleton />
      ) : queueQuery.isLoadingError ? (
        <ApiErrorAlert error={queueQuery.error} onRetry={() => void queueQuery.refetch()} />
      ) : (
        <>
          {queueQuery.isRefetchError && (
            <ApiErrorAlert error={queueQuery.error} onRetry={() => void queueQuery.refetch()} />
          )}
          {rows.length === 0 ? (
            <BillingEmpty hasFilter={propertyId !== undefined} onClearFilter={() => setPropertyFilter('')} />
          ) : (
            <>
              {/* `w-0 min-w-full`: bảng có ô nhập nên rộng tối thiểu lớn; không cho bề rộng đó kéo giãn cả trang (layout
                  không có `min-w-0`), bảng tự cuộn ngang trong khung khi vùng nội dung hẹp. */}
              <div className="md:w-0 md:min-w-full md:overflow-x-auto md:rounded-xl md:border md:bg-card md:shadow-sm">
                <table className="w-full text-sm max-md:block">
                  <thead className="bg-muted max-md:sr-only">
                    <tr className="border-b text-left">
                      <th scope="col" className="px-3 py-2 font-semibold text-muted-foreground">
                        Phòng
                      </th>
                      <th scope="col" className="px-3 py-2 font-semibold text-muted-foreground">
                        Điện
                      </th>
                      <th scope="col" className="px-3 py-2 font-semibold text-muted-foreground">
                        Nước
                      </th>
                      <th scope="col" className="px-3 py-2 text-right font-semibold text-muted-foreground">
                        Tạm tính
                      </th>
                    </tr>
                  </thead>
                  <tbody className="max-md:flex max-md:flex-col max-md:gap-3 md:[&_tr:last-child]:border-0">
                    {rows.map((item) => {
                      const draftInvoiceId = draftIdOf(item)
                      return (
                        <BillingQueueRow
                          key={item.contractId}
                          item={item}
                          control={control}
                          draftInvoiceId={draftInvoiceId}
                          selected={draftInvoiceId !== null && selectedIds.has(draftInvoiceId)}
                          onSelectedChange={(selected) => draftInvoiceId !== null && setSelected(draftInvoiceId, selected)}
                          error={rowErrors.get(item.contractId)?.message ?? null}
                          disabled={isRunning}
                          onUploadingChange={(uploading) => setUploadingCount((count) => count + (uploading ? 1 : -1))}
                          onRowChange={() => revalidateRow(item.contractId)}
                        />
                      )
                    })}
                  </tbody>
                </table>
              </div>

              {/* Thanh thao tác dính đáy màn để bấm được ngay sau khi nhập dòng cuối, kể cả danh sách dài. */}
              <div className="sticky bottom-0 z-10 flex flex-col gap-3 rounded-xl border bg-background/95 p-3 shadow-sm backdrop-blur md:p-4">
                {notice && (
                  <p role="alert" className="text-sm font-medium text-destructive">
                    {notice}
                  </p>
                )}
                <div className="flex flex-col gap-3 xl:flex-row xl:items-center xl:justify-between">
                  <p className="text-sm text-muted-foreground">
                    {newRows.length > 0 && `${readyCount}/${newRows.length} phòng đã nhập đủ chỉ số`}
                    {newRows.length > 0 && draftRows.length > 0 && ' · '}
                    {draftRows.length > 0 && `${selectedJobs.length}/${draftRows.length} nháp được chọn`}
                  </p>
                  <div className="flex flex-col gap-3 md:flex-row md:flex-wrap md:items-center md:justify-end">
                    {draftRows.length > 0 && (
                      <label className="flex items-center gap-2 text-sm font-medium whitespace-nowrap">
                        <Checkbox
                          checked={allDraftsSelected}
                          disabled={isRunning}
                          onCheckedChange={(checked) =>
                            setSelectedIds(
                              checked === true ? new Set(draftRows.map((item) => draftIdOf(item)!)) : new Set(),
                            )
                          }
                        />
                        Chọn mọi nháp
                      </label>
                    )}
                    {draftRows.length > 0 && (
                      <Button
                        type="button"
                        variant="outline"
                        size="page"
                        disabled={isRunning || selectedJobs.length === 0}
                        onClick={() => setIsIssueDialogOpen(true)}
                      >
                        {issueMutation.isPending && <Spinner />}
                        Phát hành đã chọn ({selectedJobs.length})
                      </Button>
                    )}
                    {newRows.length > 0 && (
                      <Button
                        type="button"
                        size="page"
                        disabled={isRunning || uploadingCount > 0}
                        onClick={() => void handleSave()}
                      >
                        {saveMutation.isPending && <Spinner />}
                        Lưu nháp các phòng đã nhập
                      </Button>
                    )}
                  </div>
                </div>
              </div>
            </>
          )}
        </>
      )}

      <ConfirmDialog
        open={isIssueDialogOpen}
        onOpenChange={setIsIssueDialogOpen}
        title={`Phát hành ${selectedJobs.length} hóa đơn`}
        description={`Hóa đơn của ${selectedJobs.map((job) => `phòng ${job.item.roomCode}`).join(', ')} được gửi tới người thuê kèm thông báo; hạn thanh toán tính từ hôm nay. Sau khi phát hành chỉ sửa, hủy được khi người thuê chưa trả đồng nào.`}
        confirmLabel="Phát hành"
        isPending={issueMutation.isPending}
        onConfirm={() => issueMutation.mutate(selectedJobs)}
      />
    </section>
  )
}

function BillingSkeleton() {
  return (
    <div className="flex flex-col gap-3" aria-busy="true">
      {Array.from({ length: 3 }, (_, index) => (
        <div key={index} className="flex flex-col gap-3 rounded-xl border bg-card p-4">
          <Skeleton className="h-5 w-1/3" />
          <Skeleton className="h-4 w-1/2" />
          <div className="grid gap-3 md:grid-cols-3">
            <Skeleton className="h-9" />
            <Skeleton className="h-9" />
            <Skeleton className="h-9" />
          </div>
        </div>
      ))}
    </div>
  )
}

function BillingEmpty({ hasFilter, onClearFilter }: { hasFilter: boolean; onClearFilter: () => void }) {
  return (
    <Empty className="border">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <ClipboardCheck />
        </EmptyMedia>
        <EmptyTitle>{hasFilter ? 'Khu trọ này chưa có phòng nào cần chốt số' : 'Chưa có phòng nào cần chốt số'}</EmptyTitle>
        <EmptyDescription>
          Hợp đồng lập được hóa đơn kỳ kế tiếp từ ngày 25 của tháng đó. Hóa đơn đã lập và đã phát hành xem ở trang Hóa
          đơn.
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent className="flex-row flex-wrap justify-center">
        {hasFilter && (
          <Button type="button" variant="outline" onClick={onClearFilter}>
            Xem tất cả khu trọ
          </Button>
        )}
        <Button asChild variant="outline">
          <Link to="/landlord/invoices">Xem hóa đơn</Link>
        </Button>
      </EmptyContent>
    </Empty>
  )
}
