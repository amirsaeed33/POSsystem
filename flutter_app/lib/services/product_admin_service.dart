import '../core/api/abp_api_client.dart';
import '../core/api/json_helpers.dart';
import '../core/constants/app_endpoints.dart';

class LookupItem {
  final int id;
  final String name;

  LookupItem({required this.id, required this.name});
}

class ProductVariantDraft {
  String name;
  double extraPrice;
  bool includedInBasePrice;

  ProductVariantDraft({
    this.name = '',
    this.extraPrice = 0,
    this.includedInBasePrice = false,
  });
}

class ProductAdminService {
  final AbpApiClient _api;

  ProductAdminService(this._api);

  List<Map<String, dynamic>> _items(dynamic res) {
    if (res is Map) {
      final raw = res['items'] ?? res['Items'];
      if (raw is List) {
        return raw.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
      }
    }
    if (res is List) {
      return res.whereType<Map>().map((e) => Map<String, dynamic>.from(e)).toList();
    }
    return [];
  }

  Future<List<LookupItem>> getCategories() async {
    final res = await _api.get(AppEndpoints.categoryGetAll, queryParameters: {
      'skipCount': 0,
      'maxResultCount': 200,
    });
    return _items(res)
        .map((j) => LookupItem(
              id: asInt(j['id']),
              name: (j['name'] ?? j['displayName'] ?? 'Category').toString(),
            ))
        .where((e) => e.id > 0)
        .toList();
  }

  Future<List<LookupItem>> getBrands() async {
    final res = await _api.get(AppEndpoints.brandGetAll, queryParameters: {
      'skipCount': 0,
      'maxResultCount': 200,
    });
    return _items(res)
        .map((j) => LookupItem(
              id: asInt(j['id']),
              name: (j['name'] ?? 'Brand').toString(),
            ))
        .where((e) => e.id > 0)
        .toList();
  }

  Future<List<LookupItem>> getUnits() async {
    final res = await _api.get(AppEndpoints.unitGetAll, queryParameters: {
      'skipCount': 0,
      'maxResultCount': 200,
    });
    return _items(res)
        .map((j) => LookupItem(
              id: asInt(j['id']),
              name: (j['name'] ?? 'Unit').toString(),
            ))
        .where((e) => e.id > 0)
        .toList();
  }

  Future<int> createProduct({
    required String name,
    String? description,
    required double salePrice,
    required int categoryId,
    required int unitId,
    int? brandId,
    int? branchId,
    String? imageBase64,
  }) async {
    final body = <String, dynamic>{
      'name': name.trim(),
      'description': (description == null || description.trim().isEmpty)
          ? name.trim()
          : description.trim(),
      'barcode': 'REST-${DateTime.now().millisecondsSinceEpoch}',
      'price': salePrice,
      'wholesalePrice': 0,
      'costPrice': 0,
      'alertQuantityLimit': 0,
      'stockQuantity': 0,
      'categoryId': categoryId,
      'unitId': unitId,
      'isVisibleOnline': true,
      if (brandId != null && brandId > 0) 'brandId': brandId,
      if (branchId != null && branchId > 0) ...{
        'branchId': branchId,
        'branchIds': [branchId],
      },
      if (imageBase64 != null && imageBase64.startsWith('data:image')) 'imageBase64': imageBase64,
    };

    final res = await _api.post(AppEndpoints.productCreate, data: body);
    final map = Map<String, dynamic>.from(res as Map);
    return asInt(map['id']);
  }

  Future<void> createVariants({
    required int productId,
    required String groupName,
    required List<ProductVariantDraft> variants,
  }) async {
    final options = variants
        .where((v) => v.name.trim().isNotEmpty)
        .map((v) => {
              'name': v.name.trim(),
              'price': v.includedInBasePrice ? 0 : v.extraPrice,
              'isIncludedInBasePrice': v.includedInBasePrice,
              'isDefault': false,
            })
        .toList();
    if (options.isEmpty) return;

    await _api.post(AppEndpoints.modifierCreateGroup, data: {
      'productId': productId,
      'name': groupName.trim().isEmpty ? 'Variants' : groupName.trim(),
      'minSelection': 0,
      'maxSelection': 1,
      'isRequired': false,
      'options': options,
    });
  }
}
