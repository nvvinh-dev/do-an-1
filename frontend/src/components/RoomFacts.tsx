import { Link } from 'react-router'
import MoneyText from '@/components/MoneyText'
import { Badge } from '@/components/ui/badge'
import type { RoomDetail } from '@/types/roomTypes'

interface RoomFactsProps {
  room: RoomDetail
  /** Đường dẫn chi tiết hợp đồng hiện tại, theo vai trò đang xem; không truyền thì chỉ ghi mã. */
  contractPath?: (contractId: number) => string
}

/** Hai thẻ thông tin và giá của phòng, chỉ đọc: dùng ở L3 và dữ liệu liên quan của AD5. */
export default function RoomFacts({ room, contractPath }: RoomFactsProps) {
  return (
    <>
      <section className="flex flex-col gap-4 rounded-xl border bg-card p-4 shadow-sm md:p-6">
        <h2 className="text-lg font-bold">Thông tin phòng</h2>
        <dl className="grid gap-3 md:grid-cols-[10rem_1fr]">
          <dt className="text-muted-foreground">Diện tích</dt>
          <dd>{room.area.toLocaleString('vi-VN')} m²</dd>
          <dt className="text-muted-foreground">Số người tối đa</dt>
          <dd>{room.maxOccupants} người</dd>
          <dt className="text-muted-foreground">Mô tả</dt>
          <dd className="whitespace-pre-line wrap-anywhere">{room.description || 'Chưa có mô tả'}</dd>
          <dt className="text-muted-foreground">Tiện ích phòng</dt>
          <dd>
            {room.amenities.length === 0 ? (
              'Chưa chọn tiện ích'
            ) : (
              <ul className="flex flex-wrap gap-2">
                {room.amenities.map((amenity) => (
                  <li key={amenity.id}>
                    <Badge variant="secondary">{amenity.name}</Badge>
                  </li>
                ))}
              </ul>
            )}
          </dd>
          {room.currentContractId !== null && (
            <>
              <dt className="text-muted-foreground">Hợp đồng hiện tại</dt>
              <dd>
                {contractPath ? (
                  <Link
                    to={contractPath(room.currentContractId)}
                    className="text-primary underline underline-offset-4"
                  >
                    Xem hợp đồng #{room.currentContractId}
                  </Link>
                ) : (
                  `Hợp đồng #${room.currentContractId}`
                )}
              </dd>
            </>
          )}
        </dl>
      </section>
      <section className="flex flex-col gap-4 rounded-xl border bg-card p-4 shadow-sm md:p-6">
        <h2 className="text-lg font-bold">Giá và phí hiện hành</h2>
        <dl className="grid gap-3 md:grid-cols-[1fr_auto]">
          <dt className="text-muted-foreground">Giá thuê / tháng</dt>
          <dd>
            <MoneyText amount={room.rentPrice} />
          </dd>
          <dt className="text-muted-foreground">Điện / kWh</dt>
          <dd>
            <MoneyText amount={room.electricityUnitPrice} />
          </dd>
          <dt className="text-muted-foreground">Nước / m³</dt>
          <dd>
            <MoneyText amount={room.waterUnitPrice} />
          </dd>
        </dl>
        <h3 className="font-medium">Phí dịch vụ mỗi kỳ</h3>
        {room.serviceFees.length === 0 ? (
          <p className="text-sm text-muted-foreground">Không có phí dịch vụ cố định.</p>
        ) : (
          <ul className="flex flex-col gap-3">
            {room.serviceFees.map((fee) => (
              <li key={fee.name} className="flex flex-wrap justify-between gap-2">
                <span className="wrap-anywhere">{fee.name}</span>
                <MoneyText amount={fee.amount} />
              </li>
            ))}
          </ul>
        )}
        <p className="text-sm text-muted-foreground">
          Giá và phí này dùng khi lập hợp đồng mới. Hợp đồng hiện tại giữ nguyên mức giá đã chốt.
        </p>
      </section>
    </>
  )
}
