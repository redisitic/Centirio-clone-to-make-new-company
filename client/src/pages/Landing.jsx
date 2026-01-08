import React, { useState, useEffect } from 'react';
import { Button } from "../components/ui/button";
import { Input } from "../components/ui/input";
import { Card, CardContent, CardHeader, CardTitle } from "../components/ui/card";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "../components/ui/tabs";
import { Alert, AlertDescription } from "../components/ui/alert";
import { Checkbox } from "../components/ui/checkbox";
import { Trash2, Edit } from "lucide-react";

const API_BASE_URL = 'http://localhost:5000/api';

const shipmentAPI = {
  getAllShipments: async () => {
    const response = await fetch(`${API_BASE_URL}/shipments`);
    if (!response.ok) throw new Error('Failed to fetch shipments');
    return response.json();
  },

  getShipmentByOrderNo: async (orderNo) => {
    const response = await fetch(`${API_BASE_URL}/shipments?orderNo=${orderNo}`);
    if (!response.ok) throw new Error('Failed to fetch shipment');
    return response.json();
  },

  createShipment: async (data) => {
    const response = await fetch(`${API_BASE_URL}/shipments`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data)
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to create shipment');
    return result;
  },

  updateShipment: async (orderNo, data) => {
    const response = await fetch(`${API_BASE_URL}/shipments/${orderNo}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data)
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to update shipment');
    return result;
  },

  deleteShipment: async (orderNo) => {
    const response = await fetch(`${API_BASE_URL}/shipments/${orderNo}`, {
      method: 'DELETE'
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to delete shipment');
    return result;
  },

  createParcel: async (data) => {
    const response = await fetch(`${API_BASE_URL}/shipments/parcels`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data)
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to create parcel');
    return result;
  },

  updateParcel: async (orderNo, parcelNo, data) => {
    const response = await fetch(`${API_BASE_URL}/shipments/${orderNo}/parcels/${parcelNo}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data)
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to update parcel');
    return result;
  },

  deleteParcel: async (orderNo, parcelNo) => {
    const response = await fetch(`${API_BASE_URL}/shipments/${orderNo}/parcels/${parcelNo}`, {
      method: 'DELETE'
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.message || 'Failed to delete parcel');
    return result;
  }
};

function Landing() {
  const [shipments, setShipments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [alerts, setAlerts] = useState([]);
  const [activeTab, setActiveTab] = useState('list');

  // Form states
  const [createShipmentForm, setCreateShipmentForm] = useState({
    orderNo: '',
    createdDate: new Date().toISOString().split('T')[0],
    codeCar: '',
    codeSen: '',
    orderLines: ['']
  });

  const [editShipmentForm, setEditShipmentForm] = useState({
    orderNo: '',
    createdDate: '',
    codeCar: '',
    codeSen: '',
    orderLines: ['']
  });

  const [createParcelForm, setCreateParcelForm] = useState({
    orderNo: '',
    parcelWeight: '',
    selectedOrderLines: []
  });

  const [editParcelForm, setEditParcelForm] = useState({
    orderNo: '',
    parcelNo: null,
    parcelWeight: '',
    selectedOrderLines: []
  });

  const [availableShipments, setAvailableShipments] = useState([]);
  const [currentShipmentOrderLines, setCurrentShipmentOrderLines] = useState([]);

  useEffect(() => {
    const ws = new WebSocket('ws://localhost:5000/ws');

    ws.onopen = () => {
      console.log('Connected to WebSocket');
    };

    ws.onmessage = (event) => {
      const message = JSON.parse(event.data);
      if (message.type === 'shipments') {
        const data = (message.data || []).map(shipment => ({
          ...shipment,
          orderLines: shipment.orderLines || [],
          parcels: (shipment.parcels || []).map(parcel => ({
            ...parcel,
            orderLines: parcel.orderLines || []
          }))
        }));
        setShipments(data);
        setAvailableShipments(data);
        setLoading(false);
      }
    };

    ws.onclose = () => {
      console.log('WebSocket disconnected');
      // Optionally reconnect
    };

    ws.onerror = (error) => {
      console.error('WebSocket error:', error);
      // Fallback to API if WebSocket fails
      loadShipments();
    };

    return () => {
      ws.close();
    };
  }, []);

  const loadShipments = async () => {
    try {
      const rawData = await shipmentAPI.getAllShipments();
      const data = (rawData || []).map(shipment => ({
        ...shipment,
        orderLines: shipment.orderLines || [],
        parcels: (shipment.parcels || []).map(parcel => ({
          ...parcel,
          orderLines: parcel.orderLines || []
        }))
      }));
      setShipments(data);
      setAvailableShipments(data);
    } catch (error) {
      showAlert(error.message, 'error');
    } finally {
      setLoading(false);
    }
  };

  const showAlert = (message, type = 'success') => {
    const id = Date.now();
    setAlerts(prev => [...prev, { id, message, type }]);
    setTimeout(() => {
      setAlerts(prev => prev.filter(alert => alert.id !== id));
    }, 3000);
  };

  const handleCreateShipment = async () => {
    const { orderNo, createdDate, codeCar, codeSen, orderLines } = createShipmentForm;
    const filteredOrderLines = orderLines.filter(line => line.trim() !== '');

    if (!orderNo || !createdDate || !codeCar || !codeSen || filteredOrderLines.length === 0) {
      showAlert('Please fill in all required fields', 'error');
      return;
    }

    try {
      await shipmentAPI.createShipment({
        orderNo,
        createdDate: new Date(createdDate).toISOString(),
        codeCar,
        codeSen,
        orderLines: filteredOrderLines
      });

      showAlert('Shipment created successfully!');
      resetCreateShipmentForm();
      loadShipments();
      setActiveTab('list');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleEditShipment = async () => {
    const { orderNo, createdDate, codeCar, codeSen, orderLines } = editShipmentForm;
    const filteredOrderLines = orderLines.filter(line => line.trim() !== '');

    if (!createdDate || !codeCar || !codeSen || filteredOrderLines.length === 0) {
      showAlert('Please fill in all required fields', 'error');
      return;
    }

    try {
      await shipmentAPI.updateShipment(orderNo, {
        createdDate: new Date(createdDate).toISOString(),
        codeCar,
        codeSen,
        orderLines: filteredOrderLines
      });

      showAlert('Shipment updated successfully!');
      resetEditShipmentForm();
      loadShipments();
      setActiveTab('list');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleCreateParcel = async () => {
    const { orderNo, parcelWeight, selectedOrderLines } = createParcelForm;

    if (!orderNo || !parcelWeight || selectedOrderLines.length === 0) {
      showAlert('Please fill in all required fields', 'error');
      return;
    }

    try {
      await shipmentAPI.createParcel({
        orderNo,
        parcelWeight: parseFloat(parcelWeight),
        orderLines: selectedOrderLines
      });

      showAlert('Parcel created successfully!');
      resetCreateParcelForm();
      loadShipments();
      setActiveTab('list');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleEditParcel = async () => {
    const { orderNo, parcelNo, parcelWeight, selectedOrderLines } = editParcelForm;

    if (!parcelWeight || selectedOrderLines.length === 0) {
      showAlert('Please fill in all required fields', 'error');
      return;
    }

    try {
      await shipmentAPI.updateParcel(orderNo, parcelNo, {
        parcelWeight: parseFloat(parcelWeight),
        orderLines: selectedOrderLines
      });

      showAlert('Parcel updated successfully!');
      resetEditParcelForm();
      loadShipments();
      setActiveTab('list');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleDeleteShipment = async (orderNo) => {
    if (!confirm(`Delete shipment ${orderNo} and all its parcels?`)) return;

    try {
      await shipmentAPI.deleteShipment(orderNo);
      showAlert('Shipment deleted successfully!');
      loadShipments();
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleDeleteParcel = async (orderNo, parcelNo) => {
    if (!confirm(`Delete parcel ${parcelNo}?`)) return;

    try {
      await shipmentAPI.deleteParcel(orderNo, parcelNo);
      showAlert('Parcel deleted successfully!');
      loadShipments();
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const startEditShipment = async (orderNo) => {
    try {
      const shipment = await shipmentAPI.getShipmentByOrderNo(orderNo);
      setEditShipmentForm({
        orderNo: shipment.orderNo,
        createdDate: new Date(shipment.createdDate).toISOString().split('T')[0],
        codeCar: shipment.codeCar,
        codeSen: shipment.codeSen,
        orderLines: shipment.orderLines.length > 0 ? shipment.orderLines : ['']
      });
      setActiveTab('edit-shipment');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const startEditParcel = async (orderNo, parcelNo) => {
    try {
      const shipment = await shipmentAPI.getShipmentByOrderNo(orderNo);
      const parcel = shipment.parcels.find(p => p.parcelNo === parcelNo);
      if (!parcel) {
        showAlert('Parcel not found', 'error');
        return;
      }

      setEditParcelForm({
        orderNo,
        parcelNo,
        parcelWeight: parcel.parcelWeight.toString(),
        selectedOrderLines: parcel.orderLines
      });
      setCurrentShipmentOrderLines(shipment.orderLines);
      setActiveTab('edit-parcel');
    } catch (error) {
      showAlert(error.message, 'error');
    }
  };

  const handleShipmentSelection = (orderNo) => {
    const shipment = availableShipments.find(s => s.orderNo === orderNo);
    if (shipment) {
      setCurrentShipmentOrderLines(shipment.orderLines);
      setCreateParcelForm(prev => ({ ...prev, selectedOrderLines: [] }));
    }
  };

  const resetCreateShipmentForm = () => {
    setCreateShipmentForm({
      orderNo: '',
      createdDate: new Date().toISOString().split('T')[0],
      codeCar: '',
      codeSen: '',
      orderLines: ['']
    });
  };

  const resetEditShipmentForm = () => {
    setEditShipmentForm({
      orderNo: '',
      createdDate: '',
      codeCar: '',
      codeSen: '',
      orderLines: ['']
    });
  };

  const resetCreateParcelForm = () => {
    setCreateParcelForm({
      orderNo: '',
      parcelWeight: '',
      selectedOrderLines: []
    });
    setCurrentShipmentOrderLines([]);
  };

  const resetEditParcelForm = () => {
    setEditParcelForm({
      orderNo: '',
      parcelNo: null,
      parcelWeight: '',
      selectedOrderLines: []
    });
    setCurrentShipmentOrderLines([]);
  };

  const addOrderLine = (formType) => {
    if (formType === 'create') {
      setCreateShipmentForm(prev => ({
        ...prev,
        orderLines: [...prev.orderLines, '']
      }));
    } else if (formType === 'edit') {
      setEditShipmentForm(prev => ({
        ...prev,
        orderLines: [...prev.orderLines, '']
      }));
    }
  };

  const updateOrderLine = (index, value, formType) => {
    if (formType === 'create') {
      setCreateShipmentForm(prev => ({
        ...prev,
        orderLines: prev.orderLines.map((line, i) => i === index ? value : line)
      }));
    } else if (formType === 'edit') {
      setEditShipmentForm(prev => ({
        ...prev,
        orderLines: prev.orderLines.map((line, i) => i === index ? value : line)
      }));
    }
  };

  const removeOrderLine = (index, formType) => {
    if (formType === 'create') {
      setCreateShipmentForm(prev => ({
        ...prev,
        orderLines: prev.orderLines.filter((_, i) => i !== index)
      }));
    } else if (formType === 'edit') {
      setEditShipmentForm(prev => ({
        ...prev,
        orderLines: prev.orderLines.filter((_, i) => i !== index)
      }));
    }
  };

  return (
    <div className="container mx-auto p-6 max-w-6xl">
      <h1 className="text-3xl font-bold mb-6">Shipment Management System</h1>

      {/* Alerts */}
      <div className="mb-6 space-y-2">
        {alerts.map(alert => (
          <Alert key={alert.id} className={alert.type === 'error' ? 'border-red-500 text-red-500' : 'border-green-500 text-green-500'}>
            <AlertDescription>{alert.message}</AlertDescription>
          </Alert>
        ))}
      </div>

      <Tabs value={activeTab} onValueChange={setActiveTab}>
        <TabsList className="grid w-full grid-cols-5">
          <TabsTrigger value="list">View Shipments</TabsTrigger>
          <TabsTrigger value="create-shipment">Create Shipment</TabsTrigger>
          <TabsTrigger value="edit-shipment">Edit Shipment</TabsTrigger>
          <TabsTrigger value="create-parcel">Create Parcel</TabsTrigger>
          <TabsTrigger value="edit-parcel">Edit Parcel</TabsTrigger>
        </TabsList>

        <TabsContent value="list">
          <div className="space-y-4">
            {loading ? (
              <p className="text-muted-foreground">Loading shipments...</p>
            ) : shipments.length === 0 ? (
              <p className="text-muted-foreground">No shipments found. Create one to get started!</p>
            ) : (
              shipments.map(shipment => (
                <Card key={shipment.orderNo}>
                  <CardHeader>
                    <div className="flex justify-between items-start">
                      <div>
                        <CardTitle>Order: {shipment.orderNo}</CardTitle>
                        <p className="text-sm text-muted-foreground">Parcels: {shipment.parcelCount}</p>
                        <p className="text-sm text-muted-foreground">Created: {new Date(shipment.createdDate).toLocaleDateString()}</p>
                        <p className="text-sm text-muted-foreground">CodeCar: {shipment.codeCar}</p>
                        <p className="text-sm text-muted-foreground">CodeSen: {shipment.codeSen}</p>
                      </div>
                      <div className="flex gap-2">
                        <Button variant="outline" size="sm" onClick={() => startEditShipment(shipment.orderNo)}>
                          <Edit className="w-4 h-4 mr-1" />
                          Edit
                        </Button>
                        <Button variant="destructive" size="sm" onClick={() => handleDeleteShipment(shipment.orderNo)}>
                          <Trash2 className="w-4 h-4 mr-1" />
                          Delete
                        </Button>
                      </div>
                    </div>
                  </CardHeader>
                  <CardContent>
                    <div className="mb-4">
                      <strong>Order Lines:</strong>
                      <p className="text-sm text-muted-foreground mt-1">{shipment.orderLines.join(', ')}</p>
                    </div>
                    {shipment.parcels && shipment.parcels.length > 0 && (
                      <div>
                        <h4 className="font-semibold mb-2">Parcels:</h4>
                        <div className="space-y-2">
                          {shipment.parcels.map(parcel => (
                            <div key={parcel.parcelNo} className="bg-muted p-3 rounded-md">
                              <div className="flex justify-between items-start">
                                <div>
                                  <p><strong>Parcel #{parcel.parcelNo}</strong></p>
                                  <p className="text-sm text-muted-foreground">Weight: {parcel.parcelWeight} kg</p>
                                  <p className="text-sm text-muted-foreground">Lines: {parcel.orderLines.join(', ')}</p>
                                </div>
                                <div className="flex gap-2">
                                  <Button variant="outline" size="sm" onClick={() => startEditParcel(shipment.orderNo, parcel.parcelNo)}>
                                    <Edit className="w-4 h-4" />
                                  </Button>
                                  <Button variant="destructive" size="sm" onClick={() => handleDeleteParcel(shipment.orderNo, parcel.parcelNo)}>
                                    <Trash2 className="w-4 h-4" />
                                  </Button>
                                </div>
                              </div>
                            </div>
                          ))}
                        </div>
                      </div>
                    )}
                  </CardContent>
                </Card>
              ))
            )}
          </div>
        </TabsContent>

        <TabsContent value="create-shipment">
          <Card>
            <CardHeader>
              <CardTitle>Create New Shipment</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div>
                <label className="text-sm font-medium">Order Number *</label>
                <Input
                  value={createShipmentForm.orderNo}
                  onChange={(e) => setCreateShipmentForm(prev => ({ ...prev, orderNo: e.target.value }))}
                  placeholder="ORD-001"
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">Created Date *</label>
                <Input
                  type="date"
                  value={createShipmentForm.createdDate}
                  onChange={(e) => setCreateShipmentForm(prev => ({ ...prev, createdDate: e.target.value }))}
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">CodeCar * (format: s2/std.name.domain)</label>
                <Input
                  value={createShipmentForm.codeCar}
                  onChange={(e) => setCreateShipmentForm(prev => ({ ...prev, codeCar: e.target.value }))}
                  placeholder="std.fedexws.com"
                  required
                />
                <p className="text-xs text-muted-foreground mt-1">Example: std.fedexws.com or s2.gupta.in</p>
              </div>
              <div>
                <label className="text-sm font-medium">CodeSen * (format: Customer@site.country)</label>
                <Input
                  value={createShipmentForm.codeSen}
                  onChange={(e) => setCreateShipmentForm(prev => ({ ...prev, codeSen: e.target.value }))}
                  placeholder="ReTail@newark.us"
                  required
                />
                <p className="text-xs text-muted-foreground mt-1">Example: ReTail@newark.us or Lekmer@schenker.gbg.se</p>
              </div>
              <div>
                <label className="text-sm font-medium">Order Lines *</label>
                <div className="space-y-2">
                  {createShipmentForm.orderLines.map((line, index) => (
                    <div key={index} className="flex gap-2">
                      <Input
                        value={line}
                        onChange={(e) => updateOrderLine(index, e.target.value, 'create')}
                        placeholder={`Order Line ${index + 1}`}
                        required
                      />
                      {createShipmentForm.orderLines.length > 1 && (
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => removeOrderLine(index, 'create')}
                        >
                          Remove
                        </Button>
                      )}
                    </div>
                  ))}
                </div>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  className="mt-2"
                  onClick={() => addOrderLine('create')}
                >
                  + Add Order Line
                </Button>
              </div>
              <Button onClick={handleCreateShipment}>Create Shipment</Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="edit-shipment">
          <Card>
            <CardHeader>
              <CardTitle>Edit Shipment</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div>
                <label className="text-sm font-medium">Order Number *</label>
                <Input
                  value={editShipmentForm.orderNo}
                  readOnly
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">Created Date *</label>
                <Input
                  type="date"
                  value={editShipmentForm.createdDate}
                  onChange={(e) => setEditShipmentForm(prev => ({ ...prev, createdDate: e.target.value }))}
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">CodeCar * (format: s2/std.name.domain)</label>
                <Input
                  value={editShipmentForm.codeCar}
                  onChange={(e) => setEditShipmentForm(prev => ({ ...prev, codeCar: e.target.value }))}
                  placeholder="std.fedexws.com"
                  required
                />
                <p className="text-xs text-muted-foreground mt-1">Example: std.fedexws.com or s2.gupta.in</p>
              </div>
              <div>
                <label className="text-sm font-medium">CodeSen * (format: Customer@site.country)</label>
                <Input
                  value={editShipmentForm.codeSen}
                  onChange={(e) => setEditShipmentForm(prev => ({ ...prev, codeSen: e.target.value }))}
                  placeholder="ReTail@newark.us"
                  required
                />
                <p className="text-xs text-muted-foreground mt-1">Example: ReTail@newark.us or Lekmer@schenker.gbg.se</p>
              </div>
              <div>
                <label className="text-sm font-medium">Order Lines *</label>
                <div className="space-y-2">
                  {editShipmentForm.orderLines.map((line, index) => (
                    <div key={index} className="flex gap-2">
                      <Input
                        value={line}
                        onChange={(e) => updateOrderLine(index, e.target.value, 'edit')}
                        placeholder={`Order Line ${index + 1}`}
                        required
                      />
                      {editShipmentForm.orderLines.length > 1 && (
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => removeOrderLine(index, 'edit')}
                        >
                          Remove
                        </Button>
                      )}
                    </div>
                  ))}
                </div>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  className="mt-2"
                  onClick={() => addOrderLine('edit')}
                >
                  + Add Order Line
                </Button>
              </div>
              <Button onClick={handleEditShipment}>Update Shipment</Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="create-parcel">
          <Card>
            <CardHeader>
              <CardTitle>Create New Parcel</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div>
                <label className="text-sm font-medium">Shipment Order Number *</label>
                <select
                  className="flex h-10 w-full rounded-md border border-input bg-background px-3 py-2 text-sm ring-offset-background file:border-0 file:bg-transparent file:text-sm file:font-medium placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
                  value={createParcelForm.orderNo}
                  onChange={(e) => {
                    setCreateParcelForm(prev => ({ ...prev, orderNo: e.target.value }));
                    handleShipmentSelection(e.target.value);
                  }}
                  required
                >
                  <option value="">Select a shipment...</option>
                  {availableShipments.map(shipment => (
                    <option key={shipment.orderNo} value={shipment.orderNo}>
                      {shipment.orderNo} ({shipment.parcelCount} parcels, {shipment.orderLines.length} lines)
                    </option>
                  ))}
                </select>
                <p className="text-xs text-muted-foreground mt-1">Select an existing shipment</p>
              </div>
              <div>
                <label className="text-sm font-medium">Parcel Weight (kg) *</label>
                <Input
                  type="number"
                  step="0.01"
                  value={createParcelForm.parcelWeight}
                  onChange={(e) => setCreateParcelForm(prev => ({ ...prev, parcelWeight: e.target.value }))}
                  placeholder="5.5"
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">Order Lines *</label>
                {currentShipmentOrderLines.length === 0 ? (
                  <p className="text-sm text-muted-foreground">Please select a shipment first</p>
                ) : (
                  <div className="space-y-2 max-h-40 overflow-y-auto p-3 border rounded-md">
                    {currentShipmentOrderLines.map((line, index) => (
                      <div key={index} className="flex items-center space-x-2">
                        <Checkbox
                          id={`create-orderline-${index}`}
                          checked={createParcelForm.selectedOrderLines.includes(line)}
                          onCheckedChange={(checked) => {
                            setCreateParcelForm(prev => ({
                              ...prev,
                              selectedOrderLines: checked
                                ? [...prev.selectedOrderLines, line]
                                : prev.selectedOrderLines.filter(l => l !== line)
                            }));
                          }}
                        />
                        <label htmlFor={`create-orderline-${index}`} className="text-sm">
                          {line}
                        </label>
                      </div>
                    ))}
                  </div>
                )}
              </div>
              <Button onClick={handleCreateParcel}>Create Parcel</Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="edit-parcel">
          <Card>
            <CardHeader>
              <CardTitle>Edit Parcel</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div>
                <label className="text-sm font-medium">Shipment Order Number *</label>
                <Input
                  value={editParcelForm.orderNo}
                  readOnly
                  required
                />
                <p className="text-xs text-muted-foreground mt-1">Shipment cannot be changed when editing a parcel</p>
              </div>
              <div>
                <label className="text-sm font-medium">Parcel Weight (kg) *</label>
                <Input
                  type="number"
                  step="0.01"
                  value={editParcelForm.parcelWeight}
                  onChange={(e) => setEditParcelForm(prev => ({ ...prev, parcelWeight: e.target.value }))}
                  placeholder="5.5"
                  required
                />
              </div>
              <div>
                <label className="text-sm font-medium">Order Lines *</label>
                {currentShipmentOrderLines.length === 0 ? (
                  <p className="text-sm text-muted-foreground">Loading order lines...</p>
                ) : (
                  <div className="space-y-2 max-h-40 overflow-y-auto p-3 border rounded-md">
                    {currentShipmentOrderLines.map((line, index) => (
                      <div key={index} className="flex items-center space-x-2">
                        <Checkbox
                          id={`edit-orderline-${index}`}
                          checked={editParcelForm.selectedOrderLines.includes(line)}
                          onCheckedChange={(checked) => {
                            setEditParcelForm(prev => ({
                              ...prev,
                              selectedOrderLines: checked
                                ? [...prev.selectedOrderLines, line]
                                : prev.selectedOrderLines.filter(l => l !== line)
                            }));
                          }}
                        />
                        <label htmlFor={`edit-orderline-${index}`} className="text-sm">
                          {line}
                        </label>
                      </div>
                    ))}
                  </div>
                )}
              </div>
              <Button onClick={handleEditParcel}>Update Parcel</Button>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}

export default Landing;