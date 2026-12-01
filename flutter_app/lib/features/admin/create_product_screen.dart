import 'dart:convert';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/theme/staff_theme.dart';
import '../../services/product_admin_service.dart';
import '../../services/session_service.dart';

class CreateProductScreen extends StatefulWidget {
  final SessionService sessionService;

  const CreateProductScreen({super.key, required this.sessionService});

  @override
  State<CreateProductScreen> createState() => _CreateProductScreenState();
}

class _CreateProductScreenState extends State<CreateProductScreen> {
  final _formKey = GlobalKey<FormState>();
  final _nameCtrl = TextEditingController();
  final _descCtrl = TextEditingController();
  final _priceCtrl = TextEditingController();
  final _variantGroupCtrl = TextEditingController(text: 'Size');

  late final ProductAdminService _service;
  final _picker = ImagePicker();

  bool _bootLoading = true;
  bool _saving = false;
  String? _bootError;

  List<LookupItem> _categories = [];
  List<LookupItem> _brands = [];
  List<LookupItem> _units = [];
  int? _categoryId;
  int? _brandId;
  int? _unitId;

  Uint8List? _imageBytes;
  String? _imageBase64DataUri;
  final List<ProductVariantDraft> _variants = [];

  @override
  void initState() {
    super.initState();
    _service = ProductAdminService(widget.sessionService.apiClient);
    _boot();
  }

  @override
  void dispose() {
    _nameCtrl.dispose();
    _descCtrl.dispose();
    _priceCtrl.dispose();
    _variantGroupCtrl.dispose();
    super.dispose();
  }

  Future<void> _boot() async {
    setState(() {
      _bootLoading = true;
      _bootError = null;
    });
    try {
      await widget.sessionService.ensureStaffBranch();
      final cats = await _service.getCategories();
      final brands = await _service.getBrands();
      final units = await _service.getUnits();
      if (!mounted) return;
      setState(() {
        _categories = cats;
        _brands = brands;
        _units = units;
        _categoryId = cats.isNotEmpty ? cats.first.id : null;
        _brandId = brands.isNotEmpty ? brands.first.id : null;
        _unitId = units.isNotEmpty ? units.first.id : null;
        _bootLoading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _bootError = e.toString();
        _bootLoading = false;
      });
    }
  }

  Future<void> _pickImage() async {
    final file = await _picker.pickImage(
      source: ImageSource.gallery,
      maxWidth: 1280,
      maxHeight: 1280,
      imageQuality: 85,
    );
    if (file == null) return;
    final bytes = await file.readAsBytes();
    final mime = file.mimeType ?? 'image/jpeg';
    final b64 = base64Encode(bytes);
    setState(() {
      _imageBytes = bytes;
      _imageBase64DataUri = 'data:$mime;base64,$b64';
    });
  }

  void _addVariant() {
    setState(() {
      _variants.add(ProductVariantDraft(name: '', extraPrice: 0));
    });
  }

  void _removeVariant(int index) {
    setState(() => _variants.removeAt(index));
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    if (_categoryId == null || _unitId == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Category and unit are required. Add them in admin web first.')),
      );
      return;
    }

    final price = double.tryParse(_priceCtrl.text.trim()) ?? -1;
    if (price < 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter a valid sale price.')),
      );
      return;
    }

    setState(() => _saving = true);
    try {
      final productId = await _service.createProduct(
        name: _nameCtrl.text.trim(),
        description: _descCtrl.text.trim(),
        salePrice: price,
        categoryId: _categoryId!,
        unitId: _unitId!,
        brandId: _brandId,
        branchId: widget.sessionService.branchId,
        imageBase64: _imageBase64DataUri,
      );

      final namedVariants = _variants.where((v) => v.name.trim().isNotEmpty).toList();
      if (namedVariants.isNotEmpty) {
        await _service.createVariants(
          productId: productId,
          groupName: _variantGroupCtrl.text.trim().isEmpty ? 'Variants' : _variantGroupCtrl.text.trim(),
          variants: namedVariants,
        );
      }

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Product “${_nameCtrl.text.trim()}” created'),
          backgroundColor: StaffTheme.waiterSage,
        ),
      );
      Navigator.of(context).pop(true);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.toString()), backgroundColor: Colors.red.shade700),
      );
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: StaffTheme.adminPaper,
      appBar: AppBar(
        backgroundColor: StaffTheme.adminPaper,
        foregroundColor: StaffTheme.adminCream,
        title: Text('Create product', style: StaffTheme.title(color: StaffTheme.adminCream)),
        actions: [
          TextButton(
            onPressed: _saving ? null : _save,
            child: _saving
                ? const SizedBox(
                    width: 18,
                    height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2, color: StaffTheme.adminGold),
                  )
                : Text('Save', style: StaffTheme.title(color: StaffTheme.adminGold, size: 15)),
          ),
        ],
      ),
      body: _bootLoading
          ? const Center(child: CircularProgressIndicator(color: StaffTheme.adminGold))
          : _bootError != null
              ? Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(_bootError!,
                            textAlign: TextAlign.center,
                            style: StaffTheme.body(color: Colors.redAccent)),
                        const SizedBox(height: 12),
                        FilledButton(
                          style: FilledButton.styleFrom(backgroundColor: StaffTheme.adminGold),
                          onPressed: _boot,
                          child: const Text('Retry'),
                        ),
                      ],
                    ),
                  ),
                )
              : Form(
                  key: _formKey,
                  child: ListView(
                    padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
                    children: [
                      _sectionLabel('Photo'),
                      const SizedBox(height: 8),
                      GestureDetector(
                        onTap: _pickImage,
                        child: Container(
                          height: 180,
                          decoration: BoxDecoration(
                            color: StaffTheme.adminCard,
                            borderRadius: BorderRadius.circular(18),
                            border: Border.all(color: StaffTheme.adminLine),
                          ),
                          clipBehavior: Clip.antiAlias,
                          child: _imageBytes != null
                              ? Stack(
                                  fit: StackFit.expand,
                                  children: [
                                    Image.memory(_imageBytes!, fit: BoxFit.cover),
                                    Positioned(
                                      right: 10,
                                      top: 10,
                                      child: CircleAvatar(
                                        backgroundColor: Colors.black54,
                                        child: IconButton(
                                          icon: const Icon(Icons.edit, color: Colors.white, size: 18),
                                          onPressed: _pickImage,
                                        ),
                                      ),
                                    ),
                                  ],
                                )
                              : Column(
                                  mainAxisAlignment: MainAxisAlignment.center,
                                  children: [
                                    Icon(Icons.add_a_photo_outlined,
                                        color: StaffTheme.adminGold.withValues(alpha: 0.9), size: 36),
                                    const SizedBox(height: 8),
                                    Text('Tap to add image',
                                        style: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.7))),
                                  ],
                                ),
                        ),
                      ),
                      const SizedBox(height: 20),
                      _sectionLabel('Details'),
                      const SizedBox(height: 8),
                      _field(
                        controller: _nameCtrl,
                        label: 'Name',
                        hint: 'Product name',
                        validator: (v) =>
                            (v == null || v.trim().isEmpty) ? 'Name is required' : null,
                      ),
                      const SizedBox(height: 12),
                      _field(
                        controller: _descCtrl,
                        label: 'Description',
                        hint: 'Short description',
                        maxLines: 3,
                      ),
                      const SizedBox(height: 12),
                      _field(
                        controller: _priceCtrl,
                        label: 'Sale price',
                        hint: '0.00',
                        keyboardType: const TextInputType.numberWithOptions(decimal: true),
                        prefix: 'Rs ',
                        validator: (v) {
                          final n = double.tryParse((v ?? '').trim());
                          if (n == null || n < 0) return 'Enter a valid sale price';
                          return null;
                        },
                      ),
                      const SizedBox(height: 12),
                      _dropdown(
                        label: 'Category',
                        value: _categoryId,
                        items: _categories,
                        onChanged: (v) => setState(() => _categoryId = v),
                      ),
                      if (_brands.isNotEmpty) ...[
                        const SizedBox(height: 12),
                        _dropdown(
                          label: 'Brand',
                          value: _brandId,
                          items: _brands,
                          onChanged: (v) => setState(() => _brandId = v),
                        ),
                      ],
                      if (_units.isNotEmpty) ...[
                        const SizedBox(height: 12),
                        _dropdown(
                          label: 'Unit',
                          value: _unitId,
                          items: _units,
                          onChanged: (v) => setState(() => _unitId = v),
                        ),
                      ],
                      const SizedBox(height: 22),
                      Row(
                        children: [
                          Expanded(child: _sectionLabel('Add variant')),
                          TextButton.icon(
                            onPressed: _addVariant,
                            icon: const Icon(Icons.add, color: StaffTheme.adminGold, size: 18),
                            label: Text('Add', style: StaffTheme.title(color: StaffTheme.adminGold, size: 14)),
                          ),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Sizes / options customers pick (e.g. Small, Large). Extra price is added on top of sale price unless “Included”.',
                        style: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.55), size: 12),
                      ),
                      const SizedBox(height: 10),
                      _field(
                        controller: _variantGroupCtrl,
                        label: 'Variant group name',
                        hint: 'Size',
                      ),
                      const SizedBox(height: 10),
                      if (_variants.isEmpty)
                        Container(
                          padding: const EdgeInsets.all(16),
                          decoration: BoxDecoration(
                            color: StaffTheme.adminCard,
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(color: StaffTheme.adminLine),
                          ),
                          child: Text(
                            'No variants yet. Tap Add to create options.',
                            style: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.65)),
                          ),
                        )
                      else
                        ...List.generate(_variants.length, (i) => _variantCard(i)),
                      const SizedBox(height: 24),
                      SizedBox(
                        height: 52,
                        child: ElevatedButton(
                          onPressed: _saving ? null : _save,
                          style: ElevatedButton.styleFrom(
                            backgroundColor: StaffTheme.adminGold,
                            foregroundColor: StaffTheme.adminInk,
                            elevation: 0,
                            shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                          ),
                          child: _saving
                              ? const SizedBox(
                                  width: 22,
                                  height: 22,
                                  child: CircularProgressIndicator(strokeWidth: 2.4),
                                )
                              : Text(
                                  'Create product',
                                  style: GoogleFonts.manrope(fontWeight: FontWeight.w800, fontSize: 15),
                                ),
                        ),
                      ),
                    ],
                  ),
                ),
    );
  }

  Widget _sectionLabel(String text) => Text(
        text,
        style: StaffTheme.title(color: StaffTheme.adminCream, size: 16),
      );

  Widget _field({
    required TextEditingController controller,
    required String label,
    String? hint,
    int maxLines = 1,
    TextInputType? keyboardType,
    String? prefix,
    String? Function(String?)? validator,
  }) {
    return TextFormField(
      controller: controller,
      maxLines: maxLines,
      keyboardType: keyboardType,
      style: StaffTheme.body(color: StaffTheme.adminCream, weight: FontWeight.w600),
      validator: validator,
      decoration: InputDecoration(
        labelText: label,
        hintText: hint,
        prefixText: prefix,
        labelStyle: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.65), size: 13),
        hintStyle: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.35), size: 13),
        prefixStyle: StaffTheme.body(color: StaffTheme.adminGold, weight: FontWeight.w700),
        filled: true,
        fillColor: StaffTheme.adminCard,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: StaffTheme.adminLine),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: StaffTheme.adminLine),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: StaffTheme.adminGold, width: 1.6),
        ),
      ),
    );
  }

  Widget _dropdown({
    required String label,
    required int? value,
    required List<LookupItem> items,
    required ValueChanged<int?> onChanged,
  }) {
    return DropdownButtonFormField<int>(
      value: items.any((e) => e.id == value) ? value : null,
      dropdownColor: StaffTheme.adminCard,
      style: StaffTheme.body(color: StaffTheme.adminCream, weight: FontWeight.w600),
      decoration: InputDecoration(
        labelText: label,
        labelStyle: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.65), size: 13),
        filled: true,
        fillColor: StaffTheme.adminCard,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: StaffTheme.adminLine),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: StaffTheme.adminLine),
        ),
      ),
      items: items
          .map((e) => DropdownMenuItem(value: e.id, child: Text(e.name)))
          .toList(),
      onChanged: onChanged,
    );
  }

  Widget _variantCard(int index) {
    final v = _variants[index];
    return Container(
      margin: const EdgeInsets.only(bottom: 10),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: StaffTheme.adminCard,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: StaffTheme.adminLine),
      ),
      child: Column(
        children: [
          Row(
            children: [
              Text('Variant ${index + 1}', style: StaffTheme.title(color: StaffTheme.adminCream, size: 13)),
              const Spacer(),
              IconButton(
                onPressed: () => _removeVariant(index),
                icon: Icon(Icons.delete_outline, color: Colors.red.shade300),
              ),
            ],
          ),
          TextFormField(
            initialValue: v.name,
            onChanged: (s) => v.name = s,
            style: StaffTheme.body(color: StaffTheme.adminCream, weight: FontWeight.w600),
            decoration: InputDecoration(
              labelText: 'Variant name',
              hintText: 'e.g. Large',
              labelStyle: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.65), size: 12),
              filled: true,
              fillColor: StaffTheme.adminPaper,
              border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
            ),
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: TextFormField(
                  initialValue: v.extraPrice == 0 ? '' : v.extraPrice.toString(),
                  enabled: !v.includedInBasePrice,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                  onChanged: (s) => v.extraPrice = double.tryParse(s.trim()) ?? 0,
                  style: StaffTheme.body(color: StaffTheme.adminCream, weight: FontWeight.w600),
                  decoration: InputDecoration(
                    labelText: 'Extra price',
                    prefixText: 'Rs ',
                    labelStyle: StaffTheme.body(color: StaffTheme.adminCream.withValues(alpha: 0.65), size: 12),
                    filled: true,
                    fillColor: StaffTheme.adminPaper,
                    border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                  ),
                ),
              ),
              const SizedBox(width: 8),
              FilterChip(
                selected: v.includedInBasePrice,
                label: const Text('Included'),
                selectedColor: StaffTheme.adminGold.withValues(alpha: 0.3),
                checkmarkColor: StaffTheme.adminGold,
                labelStyle: StaffTheme.body(color: StaffTheme.adminCream, size: 12),
                onSelected: (sel) => setState(() {
                  v.includedInBasePrice = sel;
                  if (sel) v.extraPrice = 0;
                }),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
