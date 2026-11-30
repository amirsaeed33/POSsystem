import '../core/api/json_helpers.dart';

/// Backend `TableStatus`: Available=0, Occupied=1, Billed=2, Reserved=3
class RestaurantTableDto {
  final int id;
  final String tableNumber;
  final int capacity;
  final int status;
  final int? waiterId;
  final String? waiterName;
  final int? activeOrderId;
  final double? activeOrderAmount;
  final String? area;
  final bool isCarBay;
  final String? currentVehicleNumber;

  RestaurantTableDto({
    required this.id,
    required this.tableNumber,
    this.capacity = 4,
    this.status = 0,
    this.waiterId,
    this.waiterName,
    this.activeOrderId,
    this.activeOrderAmount,
    this.area,
    this.isCarBay = false,
    this.currentVehicleNumber,
  });

  bool get isAvailable => status == 0;
  bool get isOccupied => status == 1;
  bool get isBilled => status == 2;
  bool get isReserved => status == 3;

  String get displayTitle {
    if (isCarBay) {
      final plate = currentVehicleNumber?.trim();
      if (plate != null && plate.isNotEmpty) return plate;
      return tableNumber.isNotEmpty ? tableNumber : 'Car bay';
    }
    return tableNumber.isNotEmpty ? tableNumber : 'Table #$id';
  }

  String get statusText {
    switch (status) {
      case 0:
        return 'Available';
      case 1:
        return 'Occupied';
      case 2:
        return 'Billed';
      case 3:
        return 'Reserved';
      default:
        return 'Available';
    }
  }

  factory RestaurantTableDto.fromJson(Map<String, dynamic> json) {
    return RestaurantTableDto(
      id: asInt(json['id']),
      tableNumber: (json['tableNo'] ?? json['tableNumber'] ?? 'T-${asInt(json['id'])}').toString(),
      capacity: asInt(json['capacity'], 4),
      status: asInt(json['status']),
      waiterId: asIntOrNull(json['waiterId']),
      waiterName: asStringOrNull(json['waiterName']),
      activeOrderId: asIntOrNull(json['currentOrderId'] ?? json['activeOrderId']),
      activeOrderAmount:
          json['activeOrderAmount'] == null ? null : asDouble(json['activeOrderAmount']),
      area: asStringOrNull(json['area']),
      isCarBay: asBool(json['isCarBay']),
      currentVehicleNumber: asStringOrNull(json['currentVehicleNumber']),
    );
  }
}

class RestaurantOrderItemDto {
  final int? id;
  final int productId;
  final String productName;
  final double quantity;
  final double unitPrice;
  final double totalPrice;
  final String? notes;
  final bool isPrinted;

  RestaurantOrderItemDto({
    this.id,
    required this.productId,
    required this.productName,
    required this.quantity,
    required this.unitPrice,
    required this.totalPrice,
    this.notes,
    this.isPrinted = false,
  });

  factory RestaurantOrderItemDto.fromJson(Map<String, dynamic> json) {
    return RestaurantOrderItemDto(
      id: asIntOrNull(json['id']),
      productId: asInt(json['productId']),
      productName: json['productName']?.toString() ?? 'Item',
      quantity: asDouble(json['quantity'], 1),
      unitPrice: asDouble(json['unitPrice']),
      totalPrice: asDouble(json['lineTotal'] ?? json['totalPrice']),
      notes: asStringOrNull(json['kitchenNotes'] ?? json['notes']),
      isPrinted: asBool(json['isSentToKitchen'] ?? json['isPrinted']),
    );
  }

  Map<String, dynamic> toJson() => {
        if (id != null) 'id': id,
        'productId': productId,
        'productName': productName,
        'quantity': quantity,
        'unitPrice': unitPrice,
        'kitchenNotes': notes,
        'isSentToKitchen': isPrinted,
      };
}

class RestaurantOrderDto {
  final int id;
  final String orderNo;
  final int? tableId;
  final String? tableName;
  final int branchId;
  final int covers;
  final double subTotal;
  final double grandTotal;
  final int status;
  final List<RestaurantOrderItemDto> items;

  RestaurantOrderDto({
    required this.id,
    required this.orderNo,
    this.tableId,
    this.tableName,
    this.branchId = 0,
    this.covers = 1,
    required this.subTotal,
    required this.grandTotal,
    this.status = 0,
    this.items = const [],
  });

  factory RestaurantOrderDto.fromJson(Map<String, dynamic> json) {
    final rawLines = json['lines'] ?? json['items'];
    final items = <RestaurantOrderItemDto>[];
    if (rawLines is List) {
      for (final i in rawLines) {
        if (i is Map) {
          items.add(RestaurantOrderItemDto.fromJson(Map<String, dynamic>.from(i)));
        }
      }
    }
    return RestaurantOrderDto(
      id: asInt(json['id']),
      orderNo: json['orderNo']?.toString() ?? '#${asInt(json['id'])}',
      tableId: asIntOrNull(json['tableId']),
      tableName: asStringOrNull(json['tableNo'] ?? json['tableName']),
      branchId: asInt(json['branchId']),
      covers: asInt(json['covers'], 1),
      subTotal: asDouble(json['subTotal']),
      grandTotal: asDouble(json['grandTotal']),
      status: asInt(json['status']),
      items: items,
    );
  }
}
