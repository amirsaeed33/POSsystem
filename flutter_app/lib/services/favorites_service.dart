import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'online_catalog_service.dart';

/// Local-first favorites — mirrors MAUI `FavoritesService`.
class FavoritesService extends ChangeNotifier {
  final OnlineCatalogService _catalog;
  final Set<int> _ids = {};
  int _branchId = 0;
  String? _phone;

  FavoritesService(this._catalog);

  Set<int> get ids => Set.unmodifiable(_ids);
  bool isFavorite(int productId) => _ids.contains(productId);

  Future<void> initialize({required int branchId, String? phone}) async {
    _branchId = branchId;
    if (phone != null && phone.trim().isNotEmpty) {
      _phone = phone.trim();
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('sp.customerPhone', _phone!);
    } else {
      final prefs = await SharedPreferences.getInstance();
      final saved = prefs.getString('sp.customerPhone');
      if (saved != null && saved.trim().isNotEmpty) _phone = saved.trim();
    }
    await _loadLocal(branchId);
    notifyListeners();
    _syncServer();
  }

  Future<void> updatePhone(String phone) async {
    if (phone.trim().isEmpty) return;
    _phone = phone.trim();
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString('sp.customerPhone', _phone!);
    _syncServer();
  }

  Future<bool> toggle(int productId) async {
    if (productId <= 0) return false;
    final wasFav = _ids.contains(productId);
    if (wasFav) {
      _ids.remove(productId);
    } else {
      _ids.add(productId);
    }
    await _saveLocal();
    notifyListeners();

    // Background server sync (guest-safe when phone missing — local still works).
    () async {
      try {
        final ok = await _catalog.toggleFavorite(
          productId,
          branchId: _branchId > 0 ? _branchId : null,
          phone: _phone,
        );
        // If server rejects without phone, local state still kept.
        if (!ok && (_phone == null || _phone!.length < 7)) {
          return;
        }
        final server = await _catalog.getFavoriteProductIds(
          branchId: _branchId > 0 ? _branchId : null,
          phone: _phone,
        );
        if (server.isNotEmpty || (_phone != null && _phone!.length >= 7)) {
          // Merge server truth when we have identity
          if (_phone != null && _phone!.length >= 7) {
            _ids
              ..clear()
              ..addAll(server);
            // Keep optimistic local if toggle succeeded but refetch lagging
            if (!wasFav) _ids.add(productId);
            if (wasFav) _ids.remove(productId);
            await _saveLocal();
            notifyListeners();
          }
        }
      } catch (_) {}
    }();

    return !wasFav;
  }

  Future<void> _loadLocal(int branchId) async {
    _ids.clear();
    final prefs = await SharedPreferences.getInstance();
    final key = branchId > 0 ? 'smartpos_store_favorites_$branchId' : 'smartpos_store_favorites';
    var json = prefs.getString(key) ?? prefs.getString('smartpos_store_favorites') ?? '';
    if (json.isEmpty) return;
    try {
      final list = (jsonDecode(json) as List).map((e) => int.tryParse('$e') ?? 0).where((id) => id > 0);
      _ids.addAll(list);
    } catch (_) {}
  }

  Future<void> _saveLocal() async {
    final prefs = await SharedPreferences.getInstance();
    final json = jsonEncode(_ids.toList());
    final key = _branchId > 0 ? 'smartpos_store_favorites_$_branchId' : 'smartpos_store_favorites';
    await prefs.setString(key, json);
    await prefs.setString('smartpos_store_favorites', json);
  }

  Future<void> _syncServer() async {
    if (_phone == null || _phone!.length < 7) return;
    try {
      final server = await _catalog.getFavoriteProductIds(
        branchId: _branchId > 0 ? _branchId : null,
        phone: _phone,
      );
      final localOnly = _ids.where((id) => !server.contains(id)).toList();
      for (final id in localOnly) {
        try {
          await _catalog.toggleFavorite(id, branchId: _branchId > 0 ? _branchId : null, phone: _phone);
        } catch (_) {}
      }
      _ids.addAll(server);
      await _saveLocal();
      notifyListeners();
    } catch (_) {}
  }
}
