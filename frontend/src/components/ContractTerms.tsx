import DetailCard, { DetailRow } from '@/components/DetailCard'
import { Fact } from '@/components/FactList'
import MoneyText from '@/components/MoneyText'
import { PhoneLink } from '@/components/PartyText'
import type { ContractDetail } from '@/types/contractTypes'
import { formatDate } from '@/utils/formatDate'
import { formatMeterIndex } from '@/utils/formatMeterIndex'
import { getPaymentMethodLabel } from '@/utils/paymentMethodLabels'

/** Điều khoản, phí dịch vụ và người ở cùng của hợp đồng, chỉ đọc: dùng ở L6 và dữ liệu liên quan của AD5. */
export default function ContractTerms({ contract }: { contract: ContractDetail }) {
  return (
    <>
      <DetailCard title="Điều khoản">
        <Fact label="Phòng">
          Phòng {contract.room.code} · {contract.room.propertyName}
        </Fact>
        <Fact label="Giá điện">
          <MoneyText amount={contract.electricityUnitPrice} /> / kWh
        </Fact>
        <Fact label="Giá nước">
          <MoneyText amount={contract.waterUnitPrice} /> / m³
        </Fact>
        <Fact label="Hạn thanh toán">{contract.paymentDueDays} ngày kể từ ngày phát hành hóa đơn</Fact>
        <Fact label="Chỉ số đầu">
          <span className="tabular-nums">
            Điện {formatMeterIndex(contract.initialElectricityIndex)} kWh · Nước{' '}
            {formatMeterIndex(contract.initialWaterIndex)} m³
          </span>
        </Fact>
        {contract.tenantConfirmedAt && (
          <Fact label="Người thuê đồng ý ngày">{formatDate(contract.tenantConfirmedAt)}</Fact>
        )}
        {contract.depositReceivedAt && (
          <Fact label="Nhận cọc">
            Ngày {formatDate(contract.depositReceivedAt)}
            {contract.depositReceivedMethod && ` · ${getPaymentMethodLabel(contract.depositReceivedMethod)}`}
          </Fact>
        )}
        {contract.activatedAt && <Fact label="Có hiệu lực ngày">{formatDate(contract.activatedAt)}</Fact>}
      </DetailCard>

      {contract.serviceFees.length === 0 ? (
        <DetailCard title="Phí dịch vụ" note="Không có phí dịch vụ." />
      ) : (
        <DetailCard title="Phí dịch vụ">
          {contract.serviceFees.map((fee, index) => (
            <DetailRow key={index} term={fee.name}>
              <MoneyText amount={fee.amount} /> / tháng
            </DetailRow>
          ))}
        </DetailCard>
      )}

      {contract.occupants.length === 0 ? (
        <DetailCard title="Người ở cùng" note="Không có người ở cùng." />
      ) : (
        <DetailCard title="Người ở cùng">
          {contract.occupants.map((occupant, index) => (
            <DetailRow key={index} term={occupant.fullName}>
              {occupant.phoneNumber ? (
                <PhoneLink phoneNumber={occupant.phoneNumber} />
              ) : (
                <span className="font-normal text-muted-foreground">Không có số điện thoại</span>
              )}
            </DetailRow>
          ))}
        </DetailCard>
      )}
    </>
  )
}
