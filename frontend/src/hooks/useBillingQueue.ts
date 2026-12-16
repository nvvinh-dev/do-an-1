import { useQuery } from '@tanstack/react-query'
import { invoicesQueryKey } from '@/hooks/useInvoice'
import { getBillingQueue } from '@/services/invoiceService'

/**
 * Danh sách Chốt số tháng này (L12). Nằm dưới khóa hóa đơn nên lập, phát hành, hủy hóa đơn ở bất cứ màn nào
 * (`useInvoiceMutation`) cũng làm mới danh sách này.
 */
export function useBillingQueue(propertyId: number | undefined) {
  return useQuery({
    queryKey: [...invoicesQueryKey, 'billing-queue', { propertyId }],
    queryFn: () => getBillingQueue(propertyId),
  })
}
