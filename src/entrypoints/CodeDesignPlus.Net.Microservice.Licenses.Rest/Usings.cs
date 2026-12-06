global using CodeDesignPlus.Microservice.Api.Dtos;
global using CodeDesignPlus.Net.Logger.Extensions;
global using CodeDesignPlus.Net.Mongo.Extensions;
global using CodeDesignPlus.Net.Observability.Extensions;
global using CodeDesignPlus.Net.RabbitMQ.Extensions;
global using CodeDesignPlus.Net.ServiceBus.Extensions;
global using CodeDesignPlus.Net.Redis.Extensions;
global using CodeDesignPlus.Net.Security.Extensions;
global using Mapster;
global using MapsterMapper;
global using Mediator;
global using Microsoft.AspNetCore.Mvc;
global using C = CodeDesignPlus.Net.Core.Abstractions.Models.Criteria;
global using CodeDesignPlus.Net.Serializers;
global using NodaTime;









global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.CreateLicense;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.UpdateLicense;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.DeleteLicense;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Queries.GetLicenseById;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Queries.GetAllLicense;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.AddModule;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.RemoveModule;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.PayOrder;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetOrderById;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Commands.UpdateStateOrder;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetAllOrders;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetAnyOrderById;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetMyOrders;
global using CodeDesignPlus.Net.Microservice.Licenses.Application.Order.Queries.GetSubscription;
global using CodeDesignPlus.Net.Security.Abstractions;