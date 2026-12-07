using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
public class RequiredBlocksController(AppDbContext db) : ControllerBase
{
    [HttpGet("api/works/{workId:long}/blocks")]
    public async Task<ActionResult<IEnumerable<RequiredBlockDto>>> GetByWork(long workId)
    {
        if (!await db.Works.AnyAsync(w => w.Id == workId))
        {
            return NotFound();
        }

        var blocks = await db.RequiredBlocks
            .Where(b => b.WorkId == workId)
            .OrderBy(b => b.Name)
            .Select(b => ToDto(b))
            .ToListAsync();

        return Ok(blocks);
    }

    [HttpPost("api/works/{workId:long}/blocks")]
    public async Task<ActionResult<RequiredBlockDto>> Create(long workId, [FromBody] RequiredBlockUpsertDto dto)
    {
        if (!await db.Works.AnyAsync(w => w.Id == workId))
        {
            return NotFound();
        }

        if (dto.BlockType == BlockType.code && string.IsNullOrWhiteSpace(dto.Language))
        {
            return BadRequest(new { message = "Language is required for code blocks." });
        }

        if (dto.BlockType != BlockType.code)
        {
            dto.Language = null;
        }

        if (await db.RequiredBlocks.AnyAsync(b => b.WorkId == workId && b.Name == dto.Name))
        {
            return Conflict(new { message = $"Block '{dto.Name}' already exists in this work." });
        }

        var block = new RequiredBlock
        {
            WorkId = workId,
            Name = dto.Name,
            BlockType = dto.BlockType,
            Language = dto.Language,
            IsRequired = dto.IsRequired,
            IsUnique = dto.IsUnique,
            Comment = dto.Comment
        };

        db.RequiredBlocks.Add(block);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = block.Id }, ToDto(block));
    }

    [HttpGet("api/blocks/{id:long}")]
    public async Task<ActionResult<RequiredBlockDto>> GetById(long id)
    {
        var block = await db.RequiredBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }

        return Ok(ToDto(block));
    }

    [HttpPut("api/blocks/{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] RequiredBlockUpsertDto dto)
    {
        var block = await db.RequiredBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }

        if (dto.BlockType == BlockType.code && string.IsNullOrWhiteSpace(dto.Language))
        {
            return BadRequest(new { message = "Language is required for code blocks." });
        }

        if (dto.BlockType != BlockType.code)
        {
            dto.Language = null;
        }

        if (await db.RequiredBlocks.AnyAsync(b => b.WorkId == block.WorkId && b.Name == dto.Name && b.Id != id))
        {
            return Conflict(new { message = $"Block '{dto.Name}' already exists in this work." });
        }

        block.Name = dto.Name;
        block.BlockType = dto.BlockType;
        block.Language = dto.Language;
        block.IsRequired = dto.IsRequired;
        block.IsUnique = dto.IsUnique;
        block.Comment = dto.Comment;

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("api/blocks/{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var block = await db.RequiredBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }

        db.RequiredBlocks.Remove(block);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static RequiredBlockDto ToDto(RequiredBlock b) =>
        new(b.Id, b.Name, b.BlockType, b.Language, b.IsRequired, b.IsUnique, b.Comment);
}
